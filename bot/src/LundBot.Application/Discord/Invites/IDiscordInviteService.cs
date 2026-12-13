namespace LundBot.Application.Discord.Invites
{
    public interface IDiscordInviteService
    {
        Task<DiscordInviteDto?> CreateNonExpiringUniqueInviteAsync(ulong channelId, string reason);
        Task<DiscordInviteDto?> GetInviteAsync(string inviteCode);
    }
}
