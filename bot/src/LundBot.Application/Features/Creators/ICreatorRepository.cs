using LundBot.Domain.Creators;
using LundBot.Application.Features.Creators.Dtos;

namespace LundBot.Application.Features.Creators
{
    public interface ICreatorRepository
    {
        Task<CreatorGuildSettings?> GetSettingsByGuildIdAsync(ulong guildId);
        Task<CreatorProfile?> GetProfileByInviteCodeAsync(ulong guildId, string inviteCode);
        Task<bool> SaveCreatorRoleIdAsync(ulong guildId, ulong creatorRoleId);
        Task<bool> SaveAdvertisingChannelIdAsync(ulong guildId, ulong channelId);
        Task<bool> UpdateCooldownMinutesAsync(ulong guildId, int cooldownMinutes);
        Task<bool> TryRecordAdvertisementAsync(
            int creatorProfileId,
            int cooldownMinutes,
            DateTime advertisedAtUtc,
            ulong? messageId
        );
        Task<bool> ClearAcceptedAdvertisementMessageAsync(int creatorProfileId, ulong messageId);
        Task<bool> IsAcceptedAdvertisementAsync(int creatorProfileId, ulong messageId);
        Task<CreatorProfile?> GetProfileAsync(ulong guildId, ulong discordUserId);
        Task<IReadOnlyList<CreatorProfile>> GetProfilesForGuildAsync(ulong guildId);
        Task<bool> UpdateInviteCodeAsync(int creatorProfileId, string inviteCode);
        Task<IReadOnlyList<CreatorAccount>> GetAccountsForProfileAsync(int creatorProfileId);
        Task<IReadOnlyList<CreatorAccount>> GetAccountsForProviderAsync(
            CreatorPlatformEnum platform,
            string providerAccountId
        );
        Task<CreatorRegistrationStatusEnum> RegisterAccountAsync(
            ulong guildId,
            ulong discordUserId,
            string inviteCode,
            CreatorProviderAccountDto providerAccount
        );
        Task<bool> RemoveAccountAsync(ulong guildId, ulong discordUserId, CreatorPlatformEnum platform);
    }
}
