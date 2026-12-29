using LundBot.Domain.Creators;
using LundBot.Application.Features.Creators.Dtos;

namespace LundBot.Application.Features.Creators
{
    public interface ICreatorService
    {
        Task<bool> ConfigureCreatorRoleAsync(ulong guildId, ulong creatorRoleId);
        Task<bool> UpdateCooldownAsync(ulong guildId, int cooldownMinutes);
        Task<CreatorAdvertisingChannelConfigurationResultEnum> ConfigureAdvertisingChannelAsync(ulong guildId, ulong channelId);
        Task<CreatorRegistrationResultDto> RegisterAsync(
            ulong guildId,
            ulong discordUserId,
            CreatorPlatformEnum platform,
            string accountInput
        );
        Task<CreatorUnregistrationStatusEnum> UnregisterAsync(
            ulong guildId,
            ulong discordUserId,
            CreatorPlatformEnum platform
        );
        Task<IReadOnlyList<LundBot.Domain.Creators.CreatorProfile>> GetCreatorDirectoryAsync(ulong guildId);
        Task<CreatorAdvertisementValidationDto> ValidateAdvertisementAsync(
            ulong guildId,
            ulong channelId,
            ulong discordUserId,
            string messageContent,
            ulong? messageId = null
        );
        Task<CreatorAdvertisementValidationDto> ValidateAdvertisementEditAsync(
            ulong guildId,
            ulong channelId,
            ulong discordUserId,
            string messageContent,
            ulong? messageId = null
        );
        Task<bool> ClearAcceptedAdvertisementAsync(
            ulong guildId,
            ulong discordUserId,
            ulong messageId
        );
    }
}
