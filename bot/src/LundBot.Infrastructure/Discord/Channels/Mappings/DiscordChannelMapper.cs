using DSharpPlus;
using DSharpPlus.Entities;
using LundBot.Application.Discord.Channels;

namespace LundBot.Infrastructure.Discord.Channels.Mappings
{
    public static class DiscordChannelMapper
    {
        public static DiscordChannelDto Map(this DiscordChannel channel)
        {
            bool canSendMessages =
                channel.Type is DiscordChannelType.Text or DiscordChannelType.News;

            return new DiscordChannelDto(channel.Id, channel.Guild.Id, canSendMessages);
        }
    }
}
