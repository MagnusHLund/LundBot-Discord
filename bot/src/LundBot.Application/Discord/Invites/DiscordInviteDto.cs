using LundBot.Application.Discord.Users;

namespace LundBot.Application.Discord.Invites
{
    public sealed record DiscordInviteDto
    {
        public string InviteCode { get; }
        public int Uses { get; }
        public DiscordUserDto? Inviter { get; }
        public ulong? GuildId { get; }
        public int MaxAge { get; }
        public DateTimeOffset? ExpiresAt { get; }
        public bool IsRevoked { get; }

        public DiscordInviteDto(
            string inviteCode,
            int uses,
            DiscordUserDto? inviter,
            ulong? guildId = null,
            int maxAge = 0,
            DateTimeOffset? expiresAt = null,
            bool isRevoked = false
        )
        {
            InviteCode = inviteCode;
            Uses = uses;
            Inviter = inviter;
            GuildId = guildId;
            MaxAge = maxAge;
            ExpiresAt = expiresAt;
            IsRevoked = isRevoked;
        }
    }
}
