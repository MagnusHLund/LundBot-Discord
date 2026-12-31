using LundBot.Domain.Common;

namespace LundBot.Domain.Creators
{
    public sealed class CreatorGuildSettings : AbstractEntity
    {
        public ulong GuildId { get; set; }
        public ulong? AdvertisingChannelId { get; set; }
        public ulong? CreatorRoleId { get; set; }
        public int CooldownMinutes { get; set; }

        public CreatorGuildSettings(
            ulong guildId,
            ulong? creatorRoleId = null,
            ulong? advertisingChannelId = null,
            int cooldownMinutes = 1200
        )
        {
            GuildId = guildId;
            AdvertisingChannelId = advertisingChannelId;
            CreatorRoleId = creatorRoleId;
            CooldownMinutes = cooldownMinutes;
        }

        private CreatorGuildSettings() { }
    }
}
