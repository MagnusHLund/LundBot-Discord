using LundBot.Application.Common.Exceptions;
using LundBot.Application.Features.Creators;
using LundBot.Application.Features.Creators.Dtos;
using LundBot.Domain.Creators;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace LundBot.Infrastructure.Persistence.Repositories.Creators
{
    public sealed class CreatorRepository : ICreatorRepository
    {
        private readonly LundBotDbContext _context;
        private readonly ILogger _logger = Log.ForContext<CreatorRepository>();

        public CreatorRepository(LundBotDbContext context)
        {
            _context = context;
        }

        public async Task<CreatorGuildSettings?> GetSettingsByGuildIdAsync(ulong guildId)
        {
            try
            {
                return await _context.CreatorGuildSettings.AsNoTracking().FirstOrDefaultAsync(x => x.GuildId == guildId);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to get creator settings for guild {GuildId}.", guildId);
                throw new RepositoryException($"Failed to get creator settings for guild {guildId}.", ex);
            }
        }

        public async Task<CreatorProfile?> GetProfileByInviteCodeAsync(ulong guildId, string inviteCode)
        {
            try
            {
                return await _context.CreatorProfiles.AsNoTracking()
                    .FirstOrDefaultAsync(profile =>
                        profile.GuildId == guildId
                        && profile.InviteCode == inviteCode
                    );
            }
            catch (Exception ex)
            {
                _logger.Error(
                    ex,
                    "Failed to find a creator profile for invite code {InviteCode} in guild {GuildId}.",
                    inviteCode,
                    guildId
                );
                throw new RepositoryException("Failed to find the creator profile.", ex);
            }
        }

        public async Task<bool> SaveCreatorRoleIdAsync(ulong guildId, ulong creatorRoleId)
        {
            try
            {
                return await SaveSettingAsync(guildId, settings => settings.CreatorRoleId = creatorRoleId);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to save creator role for guild {GuildId}.", guildId);
                return false;
            }
        }

        public async Task<bool> SaveAdvertisingChannelIdAsync(ulong guildId, ulong channelId)
        {
            try
            {
                return await SaveSettingAsync(guildId, settings => settings.AdvertisingChannelId = channelId);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to save advertising channel for guild {GuildId}.", guildId);
                return false;
            }
        }

        public async Task<bool> UpdateCooldownMinutesAsync(ulong guildId, int cooldownMinutes)
        {
            try
            {
                return await SaveSettingAsync(guildId, settings => settings.CooldownMinutes = cooldownMinutes);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to update creator advertising cooldown for guild {GuildId}.", guildId);
                return false;
            }
        }

        private async Task<bool> SaveSettingAsync(
            ulong guildId,
            Action<CreatorGuildSettings> updateSetting
        )
        {
            try
            {
                CreatorGuildSettings settings = await GetOrCreateSettingsAsync(guildId);
                updateSetting(settings);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
            {
                _context.ChangeTracker.Clear();
                CreatorGuildSettings settings = await GetOrCreateSettingsAsync(guildId);
                updateSetting(settings);
                await _context.SaveChangesAsync();
                return true;
            }
        }

        public async Task<bool> TryRecordAdvertisementAsync(
            int creatorProfileId,
            int cooldownMinutes,
            DateTime advertisedAtUtc,
            ulong? messageId
        )
        {
            try
            {
                int updated = await _context.CreatorProfiles
                    .Where(profile =>
                        profile.Id == creatorProfileId
                        && (
                            profile.LastAdvertisedAtUtc == null
                            || profile.LastAdvertisedAtUtc <= advertisedAtUtc.AddMinutes(-cooldownMinutes)
                        )
                    )
                    .ExecuteUpdateAsync(setters =>
                        setters.SetProperty(profile => profile.LastAdvertisedAtUtc, advertisedAtUtc)
                    );
                if (updated != 1)
                {
                    return false;
                }
                if (messageId is ulong discordMessageId)
                {
                    bool alreadyAccepted = await _context.CreatorAcceptedAdvertisements.AnyAsync(
                        accepted =>
                            accepted.CreatorProfileId == creatorProfileId
                            && accepted.DiscordMessageId == discordMessageId
                    );
                    if (!alreadyAccepted)
                    {
                        _context.CreatorAcceptedAdvertisements.Add(
                            new CreatorAcceptedAdvertisement(creatorProfileId, discordMessageId)
                        );
                        await _context.SaveChangesAsync();
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to record advertisement for creator profile {CreatorProfileId}.", creatorProfileId);
                return false;
            }
        }

        public async Task<bool> ClearAcceptedAdvertisementMessageAsync(int creatorProfileId, ulong messageId)
        {
            try
            {
                CreatorAcceptedAdvertisement? accepted =
                    await _context.CreatorAcceptedAdvertisements.FirstOrDefaultAsync(
                        accepted =>
                            accepted.CreatorProfileId == creatorProfileId
                            && accepted.DiscordMessageId == messageId
                    );
                if (accepted is null)
                {
                    return true;
                }
                _context.CreatorAcceptedAdvertisements.Remove(accepted);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.Error(
                    ex,
                    "Failed to clear accepted advertisement message {MessageId} for creator profile {CreatorProfileId}.",
                    messageId,
                    creatorProfileId
                );
                return false;
            }
        }

        public async Task<bool> IsAcceptedAdvertisementAsync(int creatorProfileId, ulong messageId)
        {
            try
            {
                return await _context.CreatorAcceptedAdvertisements.AnyAsync(
                    accepted =>
                        accepted.CreatorProfileId == creatorProfileId
                        && accepted.DiscordMessageId == messageId
                );
            }
            catch (Exception ex)
            {
                _logger.Error(
                    ex,
                    "Failed to check accepted advertisement message {MessageId} for creator profile {CreatorProfileId}.",
                    messageId,
                    creatorProfileId
                );
                throw new RepositoryException("Failed to check accepted advertisement.", ex);
            }
        }

        private async Task<CreatorGuildSettings> GetOrCreateSettingsAsync(ulong guildId)
        {
            CreatorGuildSettings? settings = await _context.CreatorGuildSettings.FirstOrDefaultAsync(x => x.GuildId == guildId);
            if (settings is not null)
            {
                return settings;
            }

            settings = new CreatorGuildSettings(guildId);
            _context.CreatorGuildSettings.Add(settings);
            return settings;
        }

        public async Task<CreatorProfile?> GetProfileAsync(ulong guildId, ulong discordUserId)
        {
            try
            {
                return await _context
                    .CreatorProfiles.AsNoTracking()
                    .FirstOrDefaultAsync(x => x.GuildId == guildId && x.DiscordUserId == discordUserId);
            }
            catch (Exception ex)
            {
                _logger.Error(
                    ex,
                    "Failed to get creator profile for Discord user {DiscordUserId} in guild {GuildId}.",
                    discordUserId,
                    guildId
                );
                throw new RepositoryException("Failed to get the creator profile.", ex);
            }
        }

        public async Task<IReadOnlyList<CreatorProfile>> GetProfilesForGuildAsync(ulong guildId)
        {
            try
            {
                return await _context.CreatorProfiles.AsNoTracking()
                    .Include(profile => profile.Accounts)
                    .Where(profile => profile.GuildId == guildId)
                    .OrderBy(profile => profile.DiscordUserId)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to get creator profiles for guild {GuildId}.", guildId);
                throw new RepositoryException("Failed to get creator profiles for the guild.", ex);
            }
        }

        public async Task<bool> UpdateInviteCodeAsync(int creatorProfileId, string inviteCode)
        {
            try
            {
                int updated = await _context
                    .CreatorProfiles.Where(x => x.Id == creatorProfileId)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(x => x.InviteCode, inviteCode));

                return updated == 1;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to update invite for creator profile {CreatorProfileId}.", creatorProfileId);
                return false;
            }
        }

        public async Task<IReadOnlyList<CreatorAccount>> GetAccountsForProfileAsync(int creatorProfileId)
        {
            try
            {
                return await _context
                    .CreatorAccounts.AsNoTracking()
                    .Where(x => x.CreatorProfileId == creatorProfileId)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to get creator accounts for profile {CreatorProfileId}.", creatorProfileId);
                throw new RepositoryException("Failed to get creator accounts.", ex);
            }
        }

        public async Task<IReadOnlyList<CreatorAccount>> GetAccountsForProviderAsync(
            CreatorPlatformEnum platform,
            string providerAccountId
        )
        {
            try
            {
                return await _context
                    .CreatorAccounts.AsNoTracking()
                    .Where(x => x.Platform == platform && x.ProviderAccountId == providerAccountId)
                    .ToListAsync();
            }
            catch (Exception ex)
            {
                _logger.Error(
                    ex,
                    "Failed to find creator accounts for {Platform} account {ProviderAccountId}.",
                    platform,
                    providerAccountId
                );
                throw new RepositoryException("Failed to find creator accounts for the provider account.", ex);
            }
        }

        public async Task<CreatorRegistrationStatusEnum> RegisterAccountAsync(
            ulong guildId,
            ulong discordUserId,
            string inviteCode,
            CreatorProviderAccountDto providerAccount
        )
        {
            try
            {
                bool accountIsAlreadyRegistered = await _context.CreatorAccounts.AnyAsync(x =>
                    x.GuildId == guildId
                    && x.Platform == providerAccount.Platform
                    && x.ProviderAccountId == providerAccount.ProviderAccountId
                );

                if (accountIsAlreadyRegistered)
                {
                    return CreatorRegistrationStatusEnum.AccountAlreadyRegistered;
                }

                CreatorProfile? profile = await _context.CreatorProfiles.FirstOrDefaultAsync(x =>
                    x.GuildId == guildId && x.DiscordUserId == discordUserId
                );

                if (profile is not null)
                {
                    bool hasPlatformAccount = await _context.CreatorAccounts.AnyAsync(x =>
                        x.CreatorProfileId == profile.Id && x.Platform == providerAccount.Platform
                    );

                    if (hasPlatformAccount)
                    {
                        return CreatorRegistrationStatusEnum.AlreadyRegistered;
                    }
                }
                else
                {
                    profile = new CreatorProfile(guildId, discordUserId, inviteCode);
                    _context.CreatorProfiles.Add(profile);
                }

                CreatorAccount account = new CreatorAccount(
                    profile.Id,
                    guildId,
                    providerAccount.Platform,
                    providerAccount.ProviderAccountId,
                    providerAccount.DisplayName,
                    providerAccount.AccountUrl
                )
                {
                    CreatorProfile = profile,
                };

                profile.Accounts.Add(account);
                _context.CreatorAccounts.Add(account);
                await _context.SaveChangesAsync();
                return CreatorRegistrationStatusEnum.Registered;
            }
            catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
            {
                _context.ChangeTracker.Clear();
                _logger.Information(
                    "A creator account was already registered for {Platform} account {ProviderAccountId} in guild {GuildId}.",
                    providerAccount.Platform,
                    providerAccount.ProviderAccountId,
                    guildId
                );
                return CreatorRegistrationStatusEnum.AccountAlreadyRegistered;
            }
            catch (Exception ex)
            {
                _context.ChangeTracker.Clear();
                _logger.Error(
                    ex,
                    "Failed to register {Platform} account {ProviderAccountId} for Discord user {DiscordUserId} in guild {GuildId}.",
                    providerAccount.Platform,
                    providerAccount.ProviderAccountId,
                    discordUserId,
                    guildId
                );
                return CreatorRegistrationStatusEnum.Failed;
            }
        }

        public async Task<bool> RemoveAccountAsync(ulong guildId, ulong discordUserId, CreatorPlatformEnum platform)
        {
            try
            {
                CreatorProfile? profile = await _context.CreatorProfiles.FirstOrDefaultAsync(x =>
                    x.GuildId == guildId && x.DiscordUserId == discordUserId
                );

                if (profile is null)
                {
                    return false;
                }

                CreatorAccount? account = await _context.CreatorAccounts.FirstOrDefaultAsync(x =>
                    x.CreatorProfileId == profile.Id && x.Platform == platform
                );

                if (account is null)
                {
                    return false;
                }

                _context.CreatorAccounts.Remove(account);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _context.ChangeTracker.Clear();
                _logger.Error(
                    ex,
                    "Failed to remove {Platform} creator account for Discord user {DiscordUserId} in guild {GuildId}.",
                    platform,
                    discordUserId,
                    guildId
                );
                return false;
            }
        }

        private static bool IsUniqueConstraintViolation(DbUpdateException ex) =>
            ex.InnerException is MySqlException { Number: 1062 };
    }
}
