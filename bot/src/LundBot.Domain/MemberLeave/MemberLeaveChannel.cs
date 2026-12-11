using LundBot.Domain.Common;

namespace LundBot.Domain.MemberLeave
{
    public sealed class MemberLeaveChannel : AbstractEntity
    {
        public ulong GuildId { get; set; }
        public ulong ChannelId { get; set; }

        public MemberLeaveChannel(ulong guildId, ulong channelId)
        {
            GuildId = guildId;
            ChannelId = channelId;
        }

        private MemberLeaveChannel() { }
    }
}
