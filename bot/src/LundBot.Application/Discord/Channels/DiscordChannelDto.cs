namespace LundBot.Application.Discord.Channels
{
    public sealed record DiscordChannelDto
    {
        public ulong ChannelId { get; }
        public ulong GuildId { get; }
        public bool CanSendMessages { get; }
        public bool CanCreateInvites { get; }
        public bool CanManageMessages { get; }
        public bool CanReadMessageHistory { get; }

        public DiscordChannelDto(
            ulong channelId,
            ulong guildId,
            bool canSendMessages = true,
            bool canCreateInvites = false,
            bool canManageMessages = false,
            bool canReadMessageHistory = false
        )
        {
            ChannelId = channelId;
            GuildId = guildId;
            CanSendMessages = canSendMessages;
            CanCreateInvites = canCreateInvites;
            CanManageMessages = canManageMessages;
            CanReadMessageHistory = canReadMessageHistory;
        }
    }
}
