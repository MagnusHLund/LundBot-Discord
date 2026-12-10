using LundBot.Domain.MemberLeave;

namespace LundBot.Application.Features.MemberLeave
{
    public interface IMemberLeaveChannelRepository
    {
        Task<MemberLeaveChannel?> CreateAsync(ulong channelId, ulong guildId);
        Task<MemberLeaveChannel?> GetByGuildIdAsync(ulong guildId);
        Task<bool> RemoveByGuildIdAsync(ulong guildId);
    }
}
