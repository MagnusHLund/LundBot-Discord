using DSharpPlus;
using DSharpPlus.Commands;
using DSharpPlus.Entities;
using LundBot.IntegrationTests.Discord.Events.Support;
using LundBot.Presentation.Discord.RoleButtons;
using NSubstitute;
using Xunit;

namespace LundBot.IntegrationTests.Discord.Commands;

public sealed class RoleButtonCommandsTests
{
    [Fact]
    public async Task CreateRoleButton_rejects_empty_label()
    {
        CommandContext context = DiscordCommandTestDoubles.CreateContext(out DiscordClient client);
        var interactionService = DiscordCommandTestDoubles.CreateInteractionService();
        DiscordMessage message = DiscordCommandTestDoubles.CreateMessage(context, client, authoredByBot: true);
        DiscordRole role = CreateRole(1531717575338102917);
        CreateRoleButtonCommand command = new(interactionService, client);

        await command.AddRoleAssignmentButtonAsync(context, message, "   ", role);

        await interactionService.Received(1).SendResponseAsync(
            Arg.Any<CommandContext>(),
            "The button label must contain between 1 and 80 characters.",
            true
        );
    }

    [Fact]
    public async Task CreateRoleButton_rejects_everyone_role()
    {
        CommandContext context = DiscordCommandTestDoubles.CreateContext(out DiscordClient client);
        var interactionService = DiscordCommandTestDoubles.CreateInteractionService();
        DiscordMessage message = DiscordCommandTestDoubles.CreateMessage(context, client, authoredByBot: true);
        DiscordRole everyoneRole = CreateRole(context.Guild!.Id);
        CreateRoleButtonCommand command = new(interactionService, client);

        await command.AddRoleAssignmentButtonAsync(context, message, "Join", everyoneRole);

        await interactionService.Received(1).SendResponseAsync(
            Arg.Any<CommandContext>(),
            "This role cannot be assigned by a role button.",
            true
        );
    }

    [Fact]
    public async Task CreateRoleButton_rejects_message_authored_by_another_user()
    {
        CommandContext context = DiscordCommandTestDoubles.CreateContext(out DiscordClient client);
        var interactionService = DiscordCommandTestDoubles.CreateInteractionService();
        DiscordMessage message = DiscordCommandTestDoubles.CreateMessage(context, client, authoredByBot: false);
        DiscordRole role = CreateRole(1531717575338102917);
        CreateRoleButtonCommand command = new(interactionService, client);

        await command.AddRoleAssignmentButtonAsync(context, message, "Join", role);

        await interactionService.Received(1).SendResponseAsync(
            Arg.Any<CommandContext>(),
            Arg.Is<string>(response => response.Contains("bot-authored message", StringComparison.Ordinal)),
            true
        );
    }

    [Fact]
    public async Task RemoveRoleButton_reports_when_role_has_no_button_on_message()
    {
        CommandContext context = DiscordCommandTestDoubles.CreateContext(out DiscordClient client);
        var interactionService = DiscordCommandTestDoubles.CreateInteractionService();
        DiscordMessage message = DiscordCommandTestDoubles.CreateMessage(context, client, authoredByBot: true);
        DiscordRole role = CreateRole(1531717575338102917);
        RemoveRoleButtonCommand command = new(interactionService, client);

        await command.RemoveRoleAssignmentButtonAsync(context, message, role);

        await interactionService.Received(1).SendResponseAsync(
            Arg.Any<CommandContext>(),
            "This message does not have a button for that role.",
            true
        );
    }

    [Fact]
    public async Task RemoveRoleButton_rejects_message_from_another_guild()
    {
        CommandContext context = DiscordCommandTestDoubles.CreateContext(out DiscordClient client);
        var interactionService = DiscordCommandTestDoubles.CreateInteractionService();
        DiscordMessage message = DiscordCommandTestDoubles.CreateMessage(
            context,
            client,
            authoredByBot: true,
            channel: DiscordCommandTestDoubles.CreateForeignChannel()
        );
        DiscordRole role = CreateRole(1531717575338102917);
        RemoveRoleButtonCommand command = new(interactionService, client);

        await command.RemoveRoleAssignmentButtonAsync(context, message, role);

        await interactionService.Received(1).SendResponseAsync(
            Arg.Any<CommandContext>(),
            "The message must be from this server.",
            true
        );
    }

    private static DiscordRole CreateRole(ulong id)
    {
        DiscordRole role = DiscordEventData.Create<DiscordRole>();
        DiscordEventData.Set(role, "Id", id);
        DiscordEventData.Set(role, "Name", "Role");
        return role;
    }
}
