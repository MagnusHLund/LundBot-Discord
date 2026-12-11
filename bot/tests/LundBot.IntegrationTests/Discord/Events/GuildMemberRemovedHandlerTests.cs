using LundBot.Application.Discord.Messages;
using LundBot.Domain.MemberLeave;
using LundBot.IntegrationTests.Discord.Events.Support;
using LundBot.Presentation.Discord.Events.Members;
using NSubstitute;
using Xunit;

namespace LundBot.IntegrationTests.Discord.Events;

public sealed class GuildMemberRemovedHandlerTests : DiscordEventTestBase
{
    [Fact]
    public async Task Member_removed_sends_notification_to_configured_guild_channel()
    {
        ulong leaveChannelId = DiscordEventData.ChannelId + 1;
        Host.Db.MemberLeaveChannels.Add(new MemberLeaveChannel(DiscordEventData.GuildId, leaveChannelId));
        await Host.Db.SaveChangesAsync();

        await Host.Handler<GuildMemberRemovedHandler>()
            .HandleEventAsync(Host.Client, DiscordEventData.MemberRemoved(Host.Client));

        await Host
            .Messages.Received(1)
            .SendMessageAsync(
                leaveChannelId,
                Arg.Is<DiscordMessageBuilderDto>(message =>
                    message.Content.Contains("Test user") && message.Content.Contains($"<@{DiscordEventData.UserId}>")
                )
            );
    }

    [Fact]
    public async Task Member_removed_without_configured_channel_does_not_send_notification()
    {
        await Host.Handler<GuildMemberRemovedHandler>()
            .HandleEventAsync(Host.Client, DiscordEventData.MemberRemoved(Host.Client));

        await Host.Messages.DidNotReceive().SendMessageAsync(Arg.Any<ulong>(), Arg.Any<DiscordMessageBuilderDto>());
    }
}
