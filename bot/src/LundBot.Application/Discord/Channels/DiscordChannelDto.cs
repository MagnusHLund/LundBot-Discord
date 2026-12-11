namespace LundBot.Application.Discord.Channels
{
    public sealed record DiscordChannelDto
    {
        public ulong ChannelId { get; }
        public ulong GuildId { get; }
        public bool CanSendMessages { get; }

        public DiscordChannelDto(ulong channelId, ulong guildId, bool canSendMessages = true)
        {
            ChannelId = channelId;
            GuildId = guildId;
            CanSendMessages = canSendMessages;
        }
    }
}
