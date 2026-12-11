namespace LundBot.Application.Features.MemberLeave
{
    public interface IMemberLeaveService
    {
        Task<MemberLeaveChannelCreateResultEnum> CreateChannelAsync(ulong channelId, ulong guildId);
        Task<MemberLeaveChannelRemoveResultEnum> RemoveChannelAsync(ulong guildId);
        Task<bool> NotifyMemberLeftAsync(ulong guildId, ulong userId, string username);
    }
}
