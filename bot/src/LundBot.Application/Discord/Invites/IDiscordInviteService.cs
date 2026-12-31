namespace LundBot.Application.Discord.Invites
{
    public interface IDiscordInviteService
    {
        Task<DiscordInviteDto?> CreateNonExpiringUniqueInviteAsync(ulong channelId, string reason);
        Task<DiscordInviteLookupDto> GetInviteAsync(string inviteCode);
    }
}
