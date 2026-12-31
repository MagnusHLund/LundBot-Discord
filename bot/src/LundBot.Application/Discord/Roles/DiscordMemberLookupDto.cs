namespace LundBot.Application.Discord.Roles
{
    public sealed record DiscordMemberLookupDto(
        DiscordMemberLookupStatusEnum Status,
        bool IsBot
    );
}
