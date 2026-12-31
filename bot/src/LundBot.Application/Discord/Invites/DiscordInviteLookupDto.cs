namespace LundBot.Application.Discord.Invites
{
    public sealed record DiscordInviteLookupDto(
        DiscordInviteLookupStatusEnum Status,
        DiscordInviteDto? Invite
    );
}
