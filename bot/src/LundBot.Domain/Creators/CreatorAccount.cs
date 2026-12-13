using LundBot.Domain.Common;

namespace LundBot.Domain.Creators
{
    public sealed class CreatorAccount : AbstractEntity
    {
        public int CreatorProfileId { get; set; }
        public ulong GuildId { get; set; }
        public CreatorPlatformEnum Platform { get; set; }
        public string ProviderAccountId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string AccountUrl { get; set; } = string.Empty;

        public CreatorProfile CreatorProfile { get; set; } = null!;

        public CreatorAccount(
            int creatorProfileId,
            ulong guildId,
            CreatorPlatformEnum platform,
            string providerAccountId,
            string displayName,
            string accountUrl
        )
        {
            CreatorProfileId = creatorProfileId;
            GuildId = guildId;
            Platform = platform;
            ProviderAccountId = providerAccountId;
            DisplayName = displayName;
            AccountUrl = accountUrl;
        }

        private CreatorAccount() { }
    }
}
