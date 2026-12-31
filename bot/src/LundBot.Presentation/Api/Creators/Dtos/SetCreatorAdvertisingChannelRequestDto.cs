using LundBot.Presentation.Api.Common.Validation;

namespace LundBot.Presentation.Api.Creators.Dtos
{
    public sealed class SetCreatorAdvertisingChannelRequestDto
    {
        [DiscordId]
        public required ulong GuildId { get; set; }

        [DiscordId]
        public required ulong ChannelId { get; set; }
    }
}
