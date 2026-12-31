using DSharpPlus;
using DSharpPlus.Entities;
using LundBot.Application.Discord.Channels;

namespace LundBot.Infrastructure.Discord.Channels.Mappings
{
    public static class DiscordChannelMapper
    {
        public static DiscordChannelDto Map(this DiscordChannel channel)
        {
            DiscordPermissions permissions = channel.PermissionsFor(channel.Guild.CurrentMember);
            bool isMessageChannel = channel.Type is DiscordChannelType.Text or DiscordChannelType.News;
            bool canSendMessages =
                isMessageChannel && permissions.HasPermission(DiscordPermission.SendMessages);
            bool canCreateInvites = isMessageChannel && permissions.HasPermission(DiscordPermission.CreateInvite);
            bool canManageMessages = isMessageChannel && permissions.HasPermission(DiscordPermission.ManageMessages);
            bool canReadMessageHistory =
                isMessageChannel && permissions.HasPermission(DiscordPermission.ReadMessageHistory);

            return new DiscordChannelDto(
                channel.Id,
                channel.Guild.Id,
                canSendMessages,
                canCreateInvites,
                canManageMessages,
                canReadMessageHistory
            );
        }
    }
}
