using LundBot.Domain.Common;

namespace LundBot.Domain.Creators
{
    public sealed class CreatorProfile : AbstractEntity
    {
        public ulong GuildId { get; set; }
        public ulong DiscordUserId { get; set; }
        public string InviteCode { get; set; } = string.Empty;
        public DateTime? LastAdvertisedAtUtc { get; set; }
        public ulong? AcceptedAdvertisementMessageId { get; set; }
        public ICollection<CreatorAccount> Accounts { get; set; } = new List<CreatorAccount>();

        public CreatorProfile(ulong guildId, ulong discordUserId, string inviteCode)
        {
            GuildId = guildId;
            DiscordUserId = discordUserId;
            InviteCode = inviteCode;
        }

        private CreatorProfile() { }
    }
}
