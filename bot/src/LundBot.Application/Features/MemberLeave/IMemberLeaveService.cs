namespace LundBot.Application.Features.MemberLeave
{
    public interface IMemberLeaveService
    {
        Task<bool> CreateChannelAsync(ulong channelId, ulong guildId);
        Task<bool> RemoveChannelAsync(ulong guildId);
        Task<bool> NotifyMemberLeftAsync(ulong guildId, ulong userId, string username);
    }
}
