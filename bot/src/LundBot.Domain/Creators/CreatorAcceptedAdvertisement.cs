using LundBot.Domain.Common;

namespace LundBot.Domain.Creators
{
    public sealed class CreatorAcceptedAdvertisement : AbstractEntity
    {
        public int CreatorProfileId { get; set; }
        public ulong DiscordMessageId { get; set; }
        public CreatorProfile CreatorProfile { get; set; } = null!;

        public CreatorAcceptedAdvertisement(int creatorProfileId, ulong discordMessageId)
        {
            CreatorProfileId = creatorProfileId;
            DiscordMessageId = discordMessageId;
        }

        private CreatorAcceptedAdvertisement() { }
    }
}
