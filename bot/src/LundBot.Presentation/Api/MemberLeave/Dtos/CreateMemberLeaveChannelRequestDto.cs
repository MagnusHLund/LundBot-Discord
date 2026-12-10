using LundBot.Presentation.Api.Common.Validation;

namespace LundBot.Presentation.Api.MemberLeave.Dtos
{
    public sealed class CreateMemberLeaveChannelRequestDto
    {
        [DiscordId]
        public required ulong GuildId { get; set; }

        [DiscordId]
        public required ulong ChannelId { get; set; }
    }
}
