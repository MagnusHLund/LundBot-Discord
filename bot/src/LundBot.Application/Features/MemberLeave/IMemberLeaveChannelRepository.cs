using LundBot.Domain.MemberLeave;

namespace LundBot.Application.Features.MemberLeave
{
    public interface IMemberLeaveChannelRepository
    {
        Task<MemberLeaveChannelCreateResultEnum> CreateAsync(ulong channelId, ulong guildId);
        Task<MemberLeaveChannel?> GetByGuildIdAsync(ulong guildId);
        Task<MemberLeaveChannelRemoveResultEnum> RemoveByGuildIdAsync(ulong guildId);
    }
}
