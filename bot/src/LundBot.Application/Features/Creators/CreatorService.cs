using System.Collections.Concurrent;
using System.Text.RegularExpressions;
using LundBot.Application.Discord.Channels;
using LundBot.Application.Discord.Invites;
using LundBot.Application.Discord.Roles;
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
        private static readonly ConcurrentDictionary<(ulong GuildId, ulong DiscordUserId), SemaphoreSlim> _creatorLocks = new();

        private readonly ICreatorRepository _creatorRepository;
        private readonly IDiscordChannelService _discordChannelService;
        private readonly IDiscordInviteService _discordInviteService;
        private readonly IDiscordRoleService _discordRoleService;
        private readonly ICreatorStreamingPlatformService _streamingPlatformService;
        private readonly ILogger _logger = Log.ForContext<CreatorService>();

        public CreatorService(
            ICreatorRepository creatorRepository,
            IDiscordChannelService discordChannelService,
            IDiscordInviteService discordInviteService,
            IDiscordRoleService discordRoleService,
            ICreatorStreamingPlatformService streamingPlatformService
        )
        {
            _creatorRepository = creatorRepository;
            _discordChannelService = discordChannelService;
            _discordInviteService = discordInviteService;
            _discordRoleService = discordRoleService;
            _streamingPlatformService = streamingPlatformService;
        }

        public Task<bool> ConfigureCreatorRoleAsync(ulong guildId, ulong creatorRoleId) =>
            _creatorRepository.SaveCreatorRoleIdAsync(guildId, creatorRoleId);

        public Task<bool> UpdateCooldownAsync(ulong guildId, int cooldownMinutes)
        {
            if (cooldownMinutes is < 60 or > 10080)
            {
                return Task.FromResult(false);
            }
            return _creatorRepository.UpdateCooldownMinutesAsync(guildId, cooldownMinutes);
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
            )
            {
                return CreatorAdvertisingChannelConfigurationResultEnum.InvalidChannel;
            }

            return await _creatorRepository.SaveAdvertisingChannelIdAsync(guildId, channelId)
                ? CreatorAdvertisingChannelConfigurationResultEnum.Configured
                : CreatorAdvertisingChannelConfigurationResultEnum.Failed;
        }

        public async Task<CreatorRegistrationResultDto> RegisterAsync(
            ulong guildId,
            ulong discordUserId,
            CreatorPlatformEnum platform,
            string accountInput
        )
        {
            SemaphoreSlim creatorLock = GetCreatorLock(guildId, discordUserId);
            await creatorLock.WaitAsync();
            try
            {
                return await RegisterUnderLockAsync(guildId, discordUserId, platform, accountInput);
            }
            finally
            {
                creatorLock.Release();
            }
        }

        private async Task<CreatorRegistrationResultDto> RegisterUnderLockAsync(
            ulong guildId,
            ulong discordUserId,
            CreatorPlatformEnum platform,
            string accountInput
        )
        {
            CreatorGuildSettings? settings = await _creatorRepository.GetSettingsByGuildIdAsync(guildId);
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
            if (profile is not null && await IsValidCreatorInviteAsync(profile.InviteCode, guildId))
            {
                inviteCode = profile.InviteCode;
            }
            else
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

        public async Task<bool> UnregisterAsync(ulong guildId, ulong discordUserId, CreatorPlatformEnum platform)
        {
            SemaphoreSlim creatorLock = GetCreatorLock(guildId, discordUserId);
            await creatorLock.WaitAsync();
            try
            {
                return await UnregisterUnderLockAsync(guildId, discordUserId, platform);
            }
            finally
            {
                creatorLock.Release();
            }
        }

        private async Task<bool> UnregisterUnderLockAsync(
            ulong guildId,
            ulong discordUserId,
            CreatorPlatformEnum platform
        )
        {
            CreatorProfile? profile = await _creatorRepository.GetProfileAsync(guildId, discordUserId);
            if (profile is null || !await _creatorRepository.RemoveAccountAsync(guildId, discordUserId, platform))
            {
                return false;
            }

            IReadOnlyList<CreatorAccount> remainingAccounts = await _creatorRepository.GetAccountsForProfileAsync(
                profile.Id
            );
            CreatorGuildSettings? settings = await _creatorRepository.GetSettingsByGuildIdAsync(guildId);
            if (remainingAccounts.Count == 0 && settings?.CreatorRoleId is ulong roleId)
            {
                await _discordRoleService.RemoveRoleFromMemberAsync(guildId, discordUserId, roleId);
            }

            return true;
        }

        public Task<IReadOnlyList<CreatorProfile>> GetCreatorDirectoryAsync(ulong guildId) =>
            _creatorRepository.GetProfilesForGuildAsync(guildId);

        public async Task<CreatorAdvertisementValidationDto> ValidateAdvertisementAsync(
            ulong guildId,
            ulong channelId,
            ulong discordUserId,
            string messageContent
        )
        {
            SemaphoreSlim creatorLock = GetCreatorLock(guildId, discordUserId);
            await creatorLock.WaitAsync();
            try
            {
                return await ValidateAdvertisementUnderLockAsync(guildId, channelId, discordUserId, messageContent);
            }
            finally
            {
                creatorLock.Release();
            }
        }

        private async Task<CreatorAdvertisementValidationDto> ValidateAdvertisementUnderLockAsync(
            ulong guildId,
            ulong channelId,
            ulong discordUserId,
            string messageContent
        )
        {
            CreatorGuildSettings? settings = await _creatorRepository.GetSettingsByGuildIdAsync(guildId);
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

            DateTime nowUtc = DateTime.UtcNow;
            if (profile.LastAdvertisedAtUtc is DateTime lastAdvertisedAtUtc)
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

            foreach (Match match in _linkRegex.Matches(messageContent))
            {
                string url = match.Value.TrimEnd('.', ',', '!', '?', ';', ':', ')', ']', '}');
                CreatorPublishedContentDto? content = await _streamingPlatformService.ResolvePublishedContentAsync(url);
                if (content is null)
                {
                    continue;
                }

                bool belongsToCreator = accounts.Any(account =>
                    account.Platform == content.Platform
                    && string.Equals(
                        account.ProviderAccountId,
                        content.ProviderAccountId,
                        StringComparison.Ordinal
                    )
                );
                if (
                    belongsToCreator
                    && ContainsCreatorInvite(content.Description, profile.InviteCode)
                )
                {
                    if (await _creatorRepository.TryRecordAdvertisementAsync(profile.Id, settings.CooldownMinutes, nowUtc))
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
                    return CreatorAdvertisementValidationDto.Rejected(
                        "I could not record your post right now. Please try again in a moment."
                    );
                }
            }

            return CreatorAdvertisementValidationDto.Rejected(
                "I could not verify this post. Use a Twitch, YouTube, or Kick link from an account registered to you, and make sure your personal Discord invite is in that channel bio or YouTube video description."
            );
        }

        private static string BuildCooldownMessage(TimeSpan remaining)
        {
            int totalMinutes = Math.Max(1, (int)Math.Ceiling(remaining.TotalMinutes));
            int hours = totalMinutes / 60;
            int minutes = totalMinutes % 60;
            return $"You have already advertised recently. Try again in {hours}h {minutes}m.";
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

        private static SemaphoreSlim GetCreatorLock(ulong guildId, ulong discordUserId) =>
            _creatorLocks.GetOrAdd((guildId, discordUserId), _ => new SemaphoreSlim(1, 1));

        private async Task<bool> IsValidCreatorInviteAsync(string inviteCode, ulong expectedGuildId)
        {
            DiscordInviteDto? invite = await _discordInviteService.GetInviteAsync(inviteCode);
            return invite is not null && IsNonExpiringInviteForGuild(invite, expectedGuildId);
        }

        private static bool IsNonExpiringInviteForGuild(DiscordInviteDto invite, ulong expectedGuildId) =>
            invite.GuildId == expectedGuildId
            && invite.MaxAge == 0
            && invite.ExpiresAt is null
            && !invite.IsRevoked
            && !string.IsNullOrWhiteSpace(invite.InviteCode);
    }
}
