using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using LundBot.Application.Discord.Channels;
using LundBot.Application.Discord.Invites;
using LundBot.Application.Discord.Roles;
using LundBot.Application.Common.Caching;
using LundBot.Domain.Creators;
using LundBot.Application.Features.Creators.Dtos;

namespace LundBot.Application.Features.Creators
{
    public sealed class CreatorService : ICreatorService
    {
        private static readonly Regex _linkRegex = new(
            @"https?://[^\s<>]+",
            RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant
        );
        private static readonly ConcurrentDictionary<
            (ulong GuildId, ulong DiscordUserId),
            CreatorLock
        > _creatorLocks = new();
        private static readonly object _creatorLocksGate = new();
        private static readonly ConcurrentDictionary<ulong, long> _creatorSettingsGenerations = new();

        private readonly ICreatorRepository _creatorRepository;
        private readonly IDiscordChannelService _discordChannelService;
        private readonly IDiscordInviteService _discordInviteService;
        private readonly IDiscordRoleService _discordRoleService;
        private readonly ICreatorStreamingPlatformService _streamingPlatformService;
        private readonly ICacheService? _cacheService;
        private readonly ILogger _logger = Log.ForContext<CreatorService>();

        public CreatorService(
            ICreatorRepository creatorRepository,
            IDiscordChannelService discordChannelService,
            IDiscordInviteService discordInviteService,
            IDiscordRoleService discordRoleService,
            ICreatorStreamingPlatformService streamingPlatformService,
            ICacheService? cacheService = null
        )
        {
            _creatorRepository = creatorRepository;
            _discordChannelService = discordChannelService;
            _discordInviteService = discordInviteService;
            _discordRoleService = discordRoleService;
            _streamingPlatformService = streamingPlatformService;
            _cacheService = cacheService;
        }

        public async Task<bool> ConfigureCreatorRoleAsync(ulong guildId, ulong creatorRoleId)
        {
            bool saved = await _creatorRepository.SaveCreatorRoleIdAsync(guildId, creatorRoleId);
            if (saved)
            {
                InvalidateCreatorSettings(guildId);
                _cacheService?.Clear(CacheKeys.CreatorSettings(guildId));
            }
            return saved;
        }

        public async Task<bool> UpdateCooldownAsync(ulong guildId, int cooldownMinutes)
        {
            if (cooldownMinutes is < 60 or > 10080)
            {
                return false;
            }
            bool saved = await _creatorRepository.UpdateCooldownMinutesAsync(guildId, cooldownMinutes);
            if (saved)
            {
                InvalidateCreatorSettings(guildId);
                _cacheService?.Clear(CacheKeys.CreatorSettings(guildId));
            }
            return saved;
        }

        public async Task<CreatorAdvertisingChannelConfigurationResultEnum> ConfigureAdvertisingChannelAsync(
            ulong guildId,
            ulong channelId
        )
        {
            DiscordChannelDto? channel = await _discordChannelService.GetChannelAsync(channelId);
            if (
                channel is null
                || channel.GuildId != guildId
                || !channel.CanSendMessages
                || !channel.CanCreateInvites
                || !channel.CanManageMessages
                || !channel.CanReadMessageHistory
            )
            {
                return CreatorAdvertisingChannelConfigurationResultEnum.InvalidChannel;
            }

            bool saved = await _creatorRepository.SaveAdvertisingChannelIdAsync(guildId, channelId);
            if (saved)
            {
                InvalidateCreatorSettings(guildId);
                _cacheService?.Clear(CacheKeys.CreatorSettings(guildId));
                return CreatorAdvertisingChannelConfigurationResultEnum.Configured;
            }
            return CreatorAdvertisingChannelConfigurationResultEnum.Failed;
        }

        public async Task<CreatorRegistrationResultDto> RegisterAsync(
            ulong guildId,
            ulong discordUserId,
            CreatorPlatformEnum platform,
            string accountInput
        )
        {
            (ulong GuildId, ulong DiscordUserId) lockKey = (guildId, discordUserId);
            CreatorLock creatorLock = AcquireCreatorLock(lockKey);
            await creatorLock.Semaphore.WaitAsync();
            try
            {
                return await RegisterUnderLockAsync(guildId, discordUserId, platform, accountInput);
            }
            finally
            {
                creatorLock.Semaphore.Release();
                ReleaseCreatorLock(lockKey, creatorLock);
            }
        }

        private async Task<CreatorRegistrationResultDto> RegisterUnderLockAsync(
            ulong guildId,
            ulong discordUserId,
            CreatorPlatformEnum platform,
            string accountInput
        )
        {
            CreatorGuildSettings? settings = await GetCreatorSettingsAsync(guildId);
            if (settings?.AdvertisingChannelId is not ulong advertisingChannelId)
            {
                return new CreatorRegistrationResultDto(CreatorRegistrationStatusEnum.SettingsNotConfigured);
            }

            if (!_streamingPlatformService.IsConfiguredForAccountResolution(platform))
            {
                return new CreatorRegistrationResultDto(CreatorRegistrationStatusEnum.ProviderNotConfigured);
            }

            CreatorProviderAccountDto? providerAccount = await _streamingPlatformService.ResolveAccountAsync(
                platform,
                accountInput
            );
            if (providerAccount is null)
            {
                return new CreatorRegistrationResultDto(CreatorRegistrationStatusEnum.InvalidAccount);
            }

            if (
                (await _creatorRepository.GetAccountsForProviderAsync(platform, providerAccount.ProviderAccountId))
                .Any(account => account.GuildId == guildId)
            )
            {
                return new CreatorRegistrationResultDto(CreatorRegistrationStatusEnum.AccountAlreadyRegistered);
            }

            CreatorProfile? profile = await _creatorRepository.GetProfileAsync(guildId, discordUserId);
            IReadOnlyList<CreatorAccount> profileAccounts = profile is null
                ? Array.Empty<CreatorAccount>()
                : await _creatorRepository.GetAccountsForProfileAsync(profile.Id);
            if (profileAccounts.Any(account => account.Platform == platform))
            {
                return new CreatorRegistrationResultDto(CreatorRegistrationStatusEnum.AlreadyRegistered);
            }

            string inviteCode;
            DiscordInviteLookupStatusEnum inviteLookupStatus = DiscordInviteLookupStatusEnum.NotFound;
            if (profile is not null)
            {
                inviteLookupStatus = await GetCreatorInviteLookupStatusAsync(profile.InviteCode, guildId);
            }

            if (profile is not null && inviteLookupStatus == DiscordInviteLookupStatusEnum.Unavailable)
            {
                return new CreatorRegistrationResultDto(CreatorRegistrationStatusEnum.Failed);
            }

            if (profile is null || inviteLookupStatus != DiscordInviteLookupStatusEnum.Found)
            {
                DiscordInviteDto? invite = await _discordInviteService.CreateNonExpiringUniqueInviteAsync(
                    advertisingChannelId,
                    $"Creator invite for Discord user {discordUserId}"
                );
                if (invite is null || !IsNonExpiringInviteForGuild(invite, guildId))
                {
                    return new CreatorRegistrationResultDto(CreatorRegistrationStatusEnum.Failed);
                }

                inviteCode = invite.InviteCode;
                if (profile is not null && !await _creatorRepository.UpdateInviteCodeAsync(profile.Id, inviteCode))
                {
                    return new CreatorRegistrationResultDto(CreatorRegistrationStatusEnum.Failed);
                }
            }
            else
            {
                inviteCode = profile.InviteCode;
            }

            CreatorRegistrationStatusEnum status = await _creatorRepository.RegisterAccountAsync(
                guildId,
                discordUserId,
                inviteCode,
                providerAccount
            );
            if (status != CreatorRegistrationStatusEnum.Registered)
            {
                return new CreatorRegistrationResultDto(status);
            }

            bool roleAssigned = settings.CreatorRoleId is not ulong roleId
                || await _discordRoleService.AssignRoleToMemberAsync(guildId, discordUserId, roleId);
            if (!roleAssigned)
            {
                _logger.Warning(
                    "Creator account registered but role assignment failed for Discord user {DiscordUserId} in guild {GuildId}.",
                    discordUserId,
                    guildId
                );
            }

            return new CreatorRegistrationResultDto(
                CreatorRegistrationStatusEnum.Registered,
                $"https://discord.gg/{inviteCode}",
                providerAccount.DisplayName,
                roleAssigned
            );
        }

        public async Task<CreatorUnregistrationStatusEnum> UnregisterAsync(
            ulong guildId,
            ulong discordUserId,
            CreatorPlatformEnum platform
        )
        {
            (ulong GuildId, ulong DiscordUserId) lockKey = (guildId, discordUserId);
            CreatorLock creatorLock = AcquireCreatorLock(lockKey);
            await creatorLock.Semaphore.WaitAsync();
            try
            {
                return await UnregisterUnderLockAsync(guildId, discordUserId, platform);
            }
            finally
            {
                creatorLock.Semaphore.Release();
                ReleaseCreatorLock(lockKey, creatorLock);
            }
        }

        private async Task<CreatorUnregistrationStatusEnum> UnregisterUnderLockAsync(
            ulong guildId,
            ulong discordUserId,
            CreatorPlatformEnum platform
        )
        {
            CreatorProfile? profile = await _creatorRepository.GetProfileAsync(guildId, discordUserId);
            if (profile is null)
            {
                return CreatorUnregistrationStatusEnum.NotRegistered;
            }

            bool accountRemoved = await _creatorRepository.RemoveAccountAsync(guildId, discordUserId, platform);

            IReadOnlyList<CreatorAccount> remainingAccounts = await _creatorRepository.GetAccountsForProfileAsync(
                profile.Id
            );
            CreatorGuildSettings? settings = await GetCreatorSettingsAsync(guildId);
            if (remainingAccounts.Count == 0 && settings?.CreatorRoleId is ulong roleId)
            {
                bool roleRemoved = await _discordRoleService.RemoveRoleFromMemberAsync(
                    guildId,
                    discordUserId,
                    roleId
                );
                if (!roleRemoved)
                {
                    return CreatorUnregistrationStatusEnum.RoleRemovalFailed;
                }
            }

            return accountRemoved
                ? CreatorUnregistrationStatusEnum.Removed
                : CreatorUnregistrationStatusEnum.NotRegistered;
        }

        public Task<IReadOnlyList<CreatorProfile>> GetCreatorDirectoryAsync(ulong guildId) =>
            _creatorRepository.GetProfilesForGuildAsync(guildId);

        public async Task<CreatorAdvertisementValidationDto> ValidateAdvertisementAsync(
            ulong guildId,
            ulong channelId,
            ulong discordUserId,
            string messageContent,
            ulong? messageId = null
        )
        {
            CreatorGuildSettings? settings = await GetCreatorSettingsAsync(guildId);
            if (settings?.AdvertisingChannelId != channelId)
            {
                return CreatorAdvertisementValidationDto.Ignored;
            }

            (ulong GuildId, ulong DiscordUserId) lockKey = (guildId, discordUserId);
            CreatorLock creatorLock = AcquireCreatorLock(lockKey);
            await creatorLock.Semaphore.WaitAsync();
            try
            {
                return await ValidateAdvertisementUnderLockAsync(
                    guildId,
                    channelId,
                    discordUserId,
                    messageContent,
                    recordCooldown: true,
                    messageId: messageId
                );
            }
            finally
            {
                creatorLock.Semaphore.Release();
                ReleaseCreatorLock(lockKey, creatorLock);
            }
        }

        public async Task<CreatorAdvertisementValidationDto> ValidateAdvertisementEditAsync(
            ulong guildId,
            ulong channelId,
            ulong discordUserId,
            string messageContent,
            ulong? messageId = null
        )
        {
            CreatorGuildSettings? settings = await GetCreatorSettingsAsync(guildId);
            if (settings?.AdvertisingChannelId != channelId)
            {
                return CreatorAdvertisementValidationDto.Ignored;
            }

            (ulong GuildId, ulong DiscordUserId) lockKey = (guildId, discordUserId);
            CreatorLock creatorLock = AcquireCreatorLock(lockKey);
            await creatorLock.Semaphore.WaitAsync();
            try
            {
                return await ValidateAdvertisementUnderLockAsync(
                    guildId,
                    channelId,
                    discordUserId,
                    messageContent,
                    recordCooldown: true,
                    messageId: messageId
                );
            }
            finally
            {
                creatorLock.Semaphore.Release();
                ReleaseCreatorLock(lockKey, creatorLock);
            }
        }

        public async Task<bool> ClearAcceptedAdvertisementAsync(
            ulong guildId,
            ulong discordUserId,
            ulong messageId
        )
        {
            CreatorProfile? profile = await _creatorRepository.GetProfileAsync(guildId, discordUserId);
            return profile is not null
                && await _creatorRepository.ClearAcceptedAdvertisementMessageAsync(profile.Id, messageId);
        }

        private async Task<CreatorAdvertisementValidationDto> ValidateAdvertisementUnderLockAsync(
            ulong guildId,
            ulong channelId,
            ulong discordUserId,
            string messageContent,
            bool recordCooldown,
            ulong? messageId
        )
        {
            CreatorGuildSettings? settings = await GetCreatorSettingsAsync(guildId);
            if (settings?.AdvertisingChannelId != channelId)
            {
                return CreatorAdvertisementValidationDto.Ignored;
            }

            CreatorProfile? profile = await _creatorRepository.GetProfileAsync(guildId, discordUserId);
            if (profile is null)
            {
                return CreatorAdvertisementValidationDto.Rejected(
                    "Only registered creators can post in this advertising channel. Ask an administrator to register you first."
                );
            }

            if (
                messageId is ulong acceptedMessageId
                && await _creatorRepository.IsAcceptedAdvertisementAsync(profile.Id, acceptedMessageId)
            )
            {
                recordCooldown = false;
            }

            DateTime nowUtc = DateTime.UtcNow;
            if (recordCooldown && profile.LastAdvertisedAtUtc is DateTime lastAdvertisedAtUtc)
            {
                DateTime nextAllowedAtUtc = lastAdvertisedAtUtc.AddMinutes(settings.CooldownMinutes);
                if (nowUtc < nextAllowedAtUtc)
                {
                    return CreatorAdvertisementValidationDto.Rejected(
                        BuildCooldownMessage(nextAllowedAtUtc - nowUtc)
                    );
                }
            }

            IReadOnlyList<CreatorAccount> accounts = await _creatorRepository.GetAccountsForProfileAsync(profile.Id);
            if (accounts.Count == 0)
            {
                return CreatorAdvertisementValidationDto.Rejected(
                    "Your creator account is not registered. Ask an administrator to register your Twitch, YouTube, or Kick account."
                );
            }

            CreatorPlatformEnum? mismatchedPlatform = null;
            bool validOwnedContentFound = false;
            foreach (Match match in _linkRegex.Matches(messageContent))
            {
                string url = match.Value.TrimEnd('.', ',', '!', '?', ';', ':', ')', ']', '}');
                CreatorPublishedContentResolutionDto resolution =
                    await _streamingPlatformService.ResolvePublishedContentAsync(url);
                if (resolution.Status == CreatorPublishedContentResolutionStatusEnum.Unavailable)
                {
                    return CreatorAdvertisementValidationDto.Retry(
                        "I could not verify this post because a platform API was temporarily unavailable. Please repost it in a moment."
                    );
                }
                if (resolution.Status == CreatorPublishedContentResolutionStatusEnum.Incomplete
                    && resolution.Content is CreatorPublishedContentDto incompleteContent)
                {
                    bool incompleteOwnershipMatches = accounts.Any(account =>
                        account.Platform == CreatorPlatformEnum.Kick
                        && string.Equals(
                            TryGetKickSlugFromAccountUrl(account.AccountUrl),
                            incompleteContent.ProviderAccountId,
                            StringComparison.OrdinalIgnoreCase
                        )
                    );
                    bool incompleteInviteMatches = ContainsCreatorInvite(
                        incompleteContent.Description,
                        profile.InviteCode
                    );
                    if (incompleteOwnershipMatches && incompleteInviteMatches)
                    {
                        if (!recordCooldown)
                        {
                            return CreatorAdvertisementValidationDto.Accepted;
                        }
                        if (await _creatorRepository.TryRecordAdvertisementAsync(
                            profile.Id,
                            settings.CooldownMinutes,
                            nowUtc,
                            messageId
                        ))
                        {
                            return CreatorAdvertisementValidationDto.Accepted;
                        }
                    }
                    return CreatorAdvertisementValidationDto.Retry(
                        "I could not fully verify this Kick post during an API outage. Lundbot will not delete it; please repost it after verification is available."
                    );
                }
                if (
                    resolution.Status != CreatorPublishedContentResolutionStatusEnum.Resolved
                    || resolution.Content is not CreatorPublishedContentDto content
                )
                {
                    continue;
                }

                bool belongsToCreator = accounts.Any(account =>
                    (
                        account.Platform == content.Platform
                        && string.Equals(
                            account.ProviderAccountId,
                            content.ProviderAccountId,
                            StringComparison.Ordinal
                        )
                    )
                    || (
                        account.Platform == CreatorPlatformEnum.Kick
                        && content.Platform == CreatorPlatformEnum.Kick
                        && string.Equals(
                            TryGetKickSlugFromAccountUrl(account.AccountUrl),
                            content.ProviderAccountId,
                            StringComparison.OrdinalIgnoreCase
                        )
                    )
                );
                _logger.Information(
                    "Validated creator advertisement ownership: GuildId={GuildId}, DiscordUserId={DiscordUserId}, Platform={Platform}, ProviderAccountId={ProviderAccountId}, BelongsToCreator={BelongsToCreator}.",
                    guildId,
                    discordUserId,
                    content.Platform,
                    content.ProviderAccountId,
                    belongsToCreator
                );
                if (!belongsToCreator)
                {
                    mismatchedPlatform = content.Platform;
                    continue;
                }
                validOwnedContentFound = true;
                bool inviteFound = ContainsCreatorInvite(content.Description, profile.InviteCode);
                _logger.Information(
                    "Checked creator invite in resolved content: GuildId={GuildId}, DiscordUserId={DiscordUserId}, Platform={Platform}, InviteFound={InviteFound}.",
                    guildId,
                    discordUserId,
                    content.Platform,
                    inviteFound
                );
                if (
                    inviteFound
                )
                {
                    if (!recordCooldown)
                    {
                        return CreatorAdvertisementValidationDto.Accepted;
                    }
                    if (await _creatorRepository.TryRecordAdvertisementAsync(
                        profile.Id,
                        settings.CooldownMinutes,
                        nowUtc,
                        messageId
                    ))
                    {
                        return CreatorAdvertisementValidationDto.Accepted;
                    }

                    CreatorProfile? latestProfile = await _creatorRepository.GetProfileAsync(guildId, discordUserId);
                    if (latestProfile?.LastAdvertisedAtUtc is DateTime latestAdvertisementAtUtc)
                    {
                        TimeSpan remaining = latestAdvertisementAtUtc.AddMinutes(settings.CooldownMinutes) - DateTime.UtcNow;
                        if (remaining > TimeSpan.Zero)
                        {
                            return CreatorAdvertisementValidationDto.Rejected(BuildCooldownMessage(remaining));
                        }
                    }
                    return CreatorAdvertisementValidationDto.Retry(
                        "I could not record your post right now. Please try again in a moment."
                    );
                }
            }

            if (mismatchedPlatform is CreatorPlatformEnum platform)
            {
                return CreatorAdvertisementValidationDto.Rejected(
                    $"That {platform} account is not registered to you. Ask an administrator to register the account before advertising it."
                );
            }
            if (validOwnedContentFound)
            {
                return CreatorAdvertisementValidationDto.Rejected(
                    "The linked Twitch, YouTube, or Kick content belongs to your registered account, but the supported description text does not contain your personal Discord invite. Twitch panels and Kick public panels are not currently validated."
                );
            }
            return CreatorAdvertisementValidationDto.Rejected(
                "I could not verify this post. Use a Twitch, YouTube, or Kick link from an account registered to you, and make sure your personal Discord invite is in that channel bio or YouTube video description."
            );
        }

        private static void InvalidateCreatorSettings(ulong guildId)
        {
            _creatorSettingsGenerations.AddOrUpdate(guildId, 1, (_, generation) => generation + 1);
        }

        private async Task<CreatorGuildSettings?> GetCreatorSettingsAsync(ulong guildId)
        {
            long generation = _creatorSettingsGenerations.GetOrAdd(guildId, 0);
            CreatorGuildSettings? cached = _cacheService?.Get<CreatorGuildSettings>(
                CacheKeys.CreatorSettings(guildId)
            );
            if (cached is not null)
            {
                return cached;
            }

            CreatorGuildSettings? settings = await _creatorRepository.GetSettingsByGuildIdAsync(guildId);
            if (settings is not null)
            {
                if (_creatorSettingsGenerations.GetOrAdd(guildId, 0) == generation)
                {
                    _cacheService?.Set(
                        CacheKeys.CreatorSettings(guildId),
                        settings,
                        TimeSpan.FromMinutes(5)
                    );
                }
            }
            return settings;
        }

        private static string BuildCooldownMessage(TimeSpan remaining)
        {
            int totalMinutes = Math.Max(1, (int)Math.Ceiling(remaining.TotalMinutes));
            int hours = totalMinutes / 60;
            int minutes = totalMinutes % 60;
            return $"You have already advertised recently. Try again in {hours}h {minutes}m.";
        }

        private static string? TryGetKickSlugFromAccountUrl(string accountUrl)
        {
            if (!Uri.TryCreate(accountUrl, UriKind.Absolute, out Uri? uri))
            {
                return null;
            }
            string host = uri.Host.ToLowerInvariant();
            if (host is not ("kick.com" or "www.kick.com"))
            {
                return null;
            }
            return uri.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        }

        private static bool ContainsCreatorInvite(string description, string inviteCode)
        {
            if (string.IsNullOrWhiteSpace(description) || string.IsNullOrWhiteSpace(inviteCode))
            {
                return false;
            }

            MatchCollection matches = _linkRegex.Matches(description);
            foreach (Match match in matches)
            {
                string url = match.Value.TrimEnd('.', ',', '!', '?', ';', ':', ')', ']', '}');
                if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri))
                {
                    continue;
                }

                string host = uri.Host.ToLowerInvariant();
                string path = uri.AbsolutePath.Trim('/');
                string foundInviteCode = host switch
                {
                    "discord.gg" or "www.discord.gg" => path,
                    "discord.com" or "www.discord.com" or "discordapp.com" or "www.discordapp.com"
                        when path.StartsWith("invite/", StringComparison.OrdinalIgnoreCase)
                        => path["invite/".Length..],
                    _ => string.Empty,
                };

                if (string.Equals(foundInviteCode, inviteCode, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static CreatorLock AcquireCreatorLock(
            (ulong GuildId, ulong DiscordUserId) lockKey
        )
        {
            lock (_creatorLocksGate)
            {
                CreatorLock creatorLock = _creatorLocks.GetOrAdd(
                    lockKey,
                    _ => new CreatorLock()
                );
                creatorLock.UseCount++;
                return creatorLock;
            }
        }

        private static void ReleaseCreatorLock(
            (ulong GuildId, ulong DiscordUserId) lockKey,
            CreatorLock creatorLock
        )
        {
            lock (_creatorLocksGate)
            {
                creatorLock.UseCount--;
                if (creatorLock.UseCount == 0)
                {
                    _creatorLocks.TryRemove(lockKey, out _);
                }
            }
        }

        private sealed class CreatorLock
        {
            public SemaphoreSlim Semaphore { get; } = new(1, 1);
            public int UseCount;
        }

        private async Task<DiscordInviteLookupStatusEnum> GetCreatorInviteLookupStatusAsync(
            string inviteCode,
            ulong expectedGuildId
        )
        {
            DiscordInviteLookupDto lookup = await _discordInviteService.GetInviteAsync(inviteCode);
            if (lookup.Status == DiscordInviteLookupStatusEnum.Unavailable)
            {
                return DiscordInviteLookupStatusEnum.Unavailable;
            }
            if (
                lookup.Status == DiscordInviteLookupStatusEnum.Found
                && lookup.Invite is DiscordInviteDto invite
                && IsNonExpiringInviteForGuild(invite, expectedGuildId)
            )
            {
                return DiscordInviteLookupStatusEnum.Found;
            }
            return DiscordInviteLookupStatusEnum.NotFound;
        }

        private static bool IsNonExpiringInviteForGuild(DiscordInviteDto invite, ulong expectedGuildId) =>
            invite.GuildId == expectedGuildId
            && invite.MaxAge == 0
            && invite.ExpiresAt is null
            && !invite.IsRevoked
            && !string.IsNullOrWhiteSpace(invite.InviteCode);

    }
}
