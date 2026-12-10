using DSharpPlus;
using DSharpPlus.Commands;
using DSharpPlus.Entities;
using LundBot.Application.Discord.Messages;
using LundBot.Presentation.Discord.Messages;
using NSubstitute;
using Xunit;

namespace LundBot.IntegrationTests.Discord.Commands;

public sealed class MessageManagementCommandsTests
{
    private const ulong _messageId = 1531717575338102918;

    [Fact]
    public async Task PostMessage_posts_content_to_a_channel_in_the_current_guild()
    {
        CommandContext context = DiscordCommandTestDoubles.CreateContext(out DiscordClient client);
        var interactionService = DiscordCommandTestDoubles.CreateInteractionService();
        IDiscordMessageService messageService = Substitute.For<IDiscordMessageService>();
        DiscordChannel channel = context.Channel;
        messageService
            .SendMessageAsync(channel.Id, Arg.Is<DiscordMessageBuilderDto>(builder => builder.Content == "Hello"))
            .Returns(new DiscordMessageDto(_messageId, channel.Id, 0, "Hello"));
        PostMessageCommand commands = new(interactionService, messageService, client);

        await commands.PostMessageAsync(context, channel, "  Hello  ");

        await messageService.Received(1).SendMessageAsync(
            channel.Id,
            Arg.Is<DiscordMessageBuilderDto>(builder => builder.Content == "Hello")
        );
    }

    [Fact]
    public async Task PostMessage_rejects_a_channel_from_another_guild()
    {
        CommandContext context = DiscordCommandTestDoubles.CreateContext(out DiscordClient client);
        var interactionService = DiscordCommandTestDoubles.CreateInteractionService();
        IDiscordMessageService messageService = Substitute.For<IDiscordMessageService>();
        DiscordChannel channel = DiscordCommandTestDoubles.CreateForeignChannel();
        PostMessageCommand commands = new(interactionService, messageService, client);

        await commands.PostMessageAsync(context, channel, "Hello");

        await messageService.DidNotReceiveWithAnyArgs().SendMessageAsync(default, default!);
        await interactionService.Received(1).SendResponseAsync(
            Arg.Any<CommandContext>(),
            "The channel must be in this server.",
            true
        );
    }

    [Fact]
    public async Task PostMessage_reports_service_failure()
    {
        CommandContext context = DiscordCommandTestDoubles.CreateContext(out DiscordClient client);
        var interactionService = DiscordCommandTestDoubles.CreateInteractionService();
        IDiscordMessageService messageService = Substitute.For<IDiscordMessageService>();
        DiscordChannel channel = context.Channel;
        messageService
            .SendMessageAsync(channel.Id, Arg.Any<DiscordMessageBuilderDto>())
            .Returns((DiscordMessageDto?)null);
        PostMessageCommand command = new(interactionService, messageService, client);

        await command.PostMessageAsync(context, channel, "Hello");

        await interactionService.Received(1).SendResponseAsync(
            Arg.Any<CommandContext>(),
            "An error occurred while processing your command. Please try again later.",
            true
        );
    }

    [Fact]
    public async Task PostMessage_rejects_whitespace_content()
    {
        CommandContext context = DiscordCommandTestDoubles.CreateContext(out DiscordClient client);
        var interactionService = DiscordCommandTestDoubles.CreateInteractionService();
        IDiscordMessageService messageService = Substitute.For<IDiscordMessageService>();
        PostMessageCommand command = new(interactionService, messageService, client);

        await command.PostMessageAsync(context, context.Channel, "  ");

        await messageService.DidNotReceiveWithAnyArgs().SendMessageAsync(default, default!);
        await interactionService.Received(1).SendResponseAsync(
            Arg.Any<CommandContext>(),
            "The message must contain between 1 and 2000 characters.",
            true
        );
    }

    [Fact]
    public async Task EditMessage_updates_a_bot_message_and_rejects_messages_from_other_authors()
    {
        CommandContext context = DiscordCommandTestDoubles.CreateContext(out DiscordClient client);
        var interactionService = DiscordCommandTestDoubles.CreateInteractionService();
        IDiscordMessageService messageService = Substitute.For<IDiscordMessageService>();
        DiscordMessage message = DiscordCommandTestDoubles.CreateMessage(context, client, authoredByBot: true);
        messageService
            .ModifyMessageAsync(message.Id, message.ChannelId, "Updated")
            .Returns(new DiscordMessageDto(message.Id, message.ChannelId, message.Author!.Id, "Updated"));
        EditMessageCommand commands = new(interactionService, messageService, client);

        await commands.EditMessageAsync(context, message, " Updated ");

        await messageService.Received(1).ModifyMessageAsync(message.Id, message.ChannelId, "Updated");

        DiscordMessage otherAuthorMessage = DiscordCommandTestDoubles.CreateMessage(
            context,
            client,
            authoredByBot: false
        );
        await commands.EditMessageAsync(context, otherAuthorMessage, "Not allowed");

        await messageService.DidNotReceive().ModifyMessageAsync(
            otherAuthorMessage.Id,
            otherAuthorMessage.ChannelId,
            "Not allowed"
        );

        await commands.EditMessageAsync(context, message, "Missing");
        await interactionService.Received(1).SendResponseAsync(
            Arg.Any<CommandContext>(),
            "An error occurred while processing your command. Please try again later.",
            true
        );
    }

    [Fact]
    public async Task RemoveMessage_requires_confirmation_and_deletes_confirmed_bot_message()
    {
        CommandContext context = DiscordCommandTestDoubles.CreateContext(out DiscordClient client);
        var interactionService = DiscordCommandTestDoubles.CreateInteractionService();
        IDiscordMessageService messageService = Substitute.For<IDiscordMessageService>();
        DiscordMessage message = DiscordCommandTestDoubles.CreateMessage(context, client, authoredByBot: true);
        messageService.DeleteMessageAsync(message.Id, message.ChannelId).Returns(true);
        RemoveMessageCommand commands = new(interactionService, messageService, client);

        await commands.RemoveMessageAsync(context, message, confirm: false);
        await messageService.DidNotReceive().DeleteMessageAsync(message.Id, message.ChannelId);

        DiscordMessage otherAuthorMessage = DiscordCommandTestDoubles.CreateMessage(
            context,
            client,
            authoredByBot: false,
            messageId: message.Id + 1
        );
        await commands.RemoveMessageAsync(context, otherAuthorMessage, confirm: true);
        await messageService.DidNotReceive().DeleteMessageAsync(
            otherAuthorMessage.Id,
            otherAuthorMessage.ChannelId
        );

        DiscordMessage foreignMessage = DiscordCommandTestDoubles.CreateMessage(
            context,
            client,
            authoredByBot: true,
            messageId: message.Id + 3,
            channel: DiscordCommandTestDoubles.CreateForeignChannel()
        );
        await commands.RemoveMessageAsync(context, foreignMessage, confirm: true);
        await messageService.DidNotReceive().DeleteMessageAsync(foreignMessage.Id, foreignMessage.ChannelId);

        await commands.RemoveMessageAsync(context, message, confirm: true);
        await messageService.Received(1).DeleteMessageAsync(message.Id, message.ChannelId);

        DiscordMessage missingMessage = DiscordCommandTestDoubles.CreateMessage(
            context,
            client,
            authoredByBot: true,
            messageId: message.Id + 2
        );
        await commands.RemoveMessageAsync(context, missingMessage, confirm: true);
        await interactionService.Received(1).SendResponseAsync(
            Arg.Any<CommandContext>(),
            "An error occurred while processing your command. Please try again later.",
            true
        );
    }
}
