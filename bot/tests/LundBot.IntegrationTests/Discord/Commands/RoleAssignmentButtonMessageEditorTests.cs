using DSharpPlus.Entities;
using LundBot.IntegrationTests.Discord.Events.Support;
using LundBot.Presentation.Discord.RoleButtons;
using Xunit;

namespace LundBot.IntegrationTests.Discord.Commands;

public sealed class RoleAssignmentButtonMessageEditorTests
{
    private const ulong _roleId = 1531717575338102917;

    [Fact]
    public void TryAddRoleButton_appends_button_and_preserves_existing_content_and_button()
    {
        DiscordButtonComponent existingButton = Button("existing", "Existing");
        DiscordMessage message = Message("Original message", existingButton);

        bool result = RoleAssignmentButtonMessageEditor.TryAddRoleButton(
            message,
            Role(_roleId),
            "Join group",
            out DiscordMessageBuilder? builder
        );

        Assert.True(result);
        Assert.NotNull(builder);
        Assert.Equal("Original message", builder.Content);
        DiscordButtonComponent[] buttons = GetButtons(builder);
        Assert.Collection(
            buttons,
            button => Assert.Equal("existing", button.CustomId),
            button =>
            {
                Assert.Equal($"roleToggle:{_roleId}", button.CustomId);
                Assert.Equal("Join group", button.Label);
            }
        );
    }

    [Fact]
    public void TryAddRoleButton_rejects_duplicate_role_buttons()
    {
        DiscordMessage message = Message("Message", Button($"roleToggle:{_roleId}", "Join"));

        bool result = RoleAssignmentButtonMessageEditor.TryAddRoleButton(
            message,
            Role(_roleId),
            "Join again",
            out DiscordMessageBuilder? builder
        );

        Assert.False(result);
        Assert.Null(builder);
    }

    [Fact]
    public void TryAddRoleButton_rejects_message_with_five_full_action_rows()
    {
        DiscordMessageBuilder source = new DiscordMessageBuilder().WithContent("Message");
        for (int row = 0; row < 5; row++)
        {
            source.AddActionRowComponent(
                Enumerable.Range(0, 5)
                    .Select(index => Button($"button-{row}-{index}", "Existing"))
                    .ToArray()
            );
        }

        DiscordMessage message = Message(source);

        bool result = RoleAssignmentButtonMessageEditor.TryAddRoleButton(
            message,
            Role(_roleId),
            "Join",
            out DiscordMessageBuilder? builder
        );

        Assert.False(result);
        Assert.Null(builder);
    }

    [Fact]
    public void TryAddRoleButton_preserves_select_component_rows()
    {
        DiscordChannelSelectComponent select = new(
            "channel-select",
            "Choose a channel",
            null,
            disabled: false,
            minOptions: 1,
            maxOptions: 1
        );
        DiscordMessageBuilder source = new DiscordMessageBuilder().WithContent("Message");
        source.AddActionRowComponent(select);
        DiscordMessage message = Message(source);

        bool result = RoleAssignmentButtonMessageEditor.TryAddRoleButton(
            message,
            Role(_roleId),
            "Join",
            out DiscordMessageBuilder? builder
        );

        Assert.True(result);
        Assert.NotNull(builder);
        Assert.Equal(2, builder.ComponentActionRows?.Count);
        Assert.IsType<DiscordChannelSelectComponent>(builder.ComponentActionRows![0].Components.Single());
        Assert.Equal($"roleToggle:{_roleId}", GetButtons(builder).Single().CustomId);
    }

    [Fact]
    public void TryRemoveRoleButton_removes_only_the_selected_role_button()
    {
        DiscordButtonComponent firstRoleButton = Button($"roleToggle:{_roleId}", "Join");
        DiscordButtonComponent otherButton = Button("unrelated", "Other");
        DiscordButtonComponent anotherRoleButton = Button("roleToggle:123456789", "Another role");
        DiscordMessage message = Message("Message", firstRoleButton, otherButton, anotherRoleButton);

        bool result = RoleAssignmentButtonMessageEditor.TryRemoveRoleButton(
            message,
            Role(_roleId),
            out DiscordMessageBuilder? builder
        );

        Assert.True(result);
        Assert.NotNull(builder);
        Assert.Equal(
            ["unrelated", "roleToggle:123456789"],
            GetButtons(builder).Select(button => button.CustomId).ToArray()
        );
    }

    [Fact]
    public void TryRemoveRoleButton_preserves_select_component_rows()
    {
        DiscordChannelSelectComponent select = new(
            "channel-select",
            "Choose a channel",
            null,
            disabled: false,
            minOptions: 1,
            maxOptions: 1
        );
        DiscordMessageBuilder source = new DiscordMessageBuilder().WithContent("Message");
        source.AddActionRowComponent(select);
        source.AddActionRowComponent(Button($"roleToggle:{_roleId}", "Join"));
        DiscordMessage message = Message(source);

        bool result = RoleAssignmentButtonMessageEditor.TryRemoveRoleButton(
            message,
            Role(_roleId),
            out DiscordMessageBuilder? builder
        );

        Assert.True(result);
        Assert.NotNull(builder);
        Assert.Single(builder.ComponentActionRows!);
        Assert.IsType<DiscordChannelSelectComponent>(builder.ComponentActionRows![0].Components.Single());
    }

    [Fact]
    public void TryRemoveRoleButton_rejects_missing_role_button()
    {
        DiscordMessage message = Message("Message", Button("unrelated", "Other"));

        bool result = RoleAssignmentButtonMessageEditor.TryRemoveRoleButton(
            message,
            Role(_roleId),
            out DiscordMessageBuilder? builder
        );

        Assert.False(result);
        Assert.Null(builder);
    }

    private static DiscordMessage Message(string content, params DiscordButtonComponent[] buttons)
    {
        DiscordMessageBuilder builder = new DiscordMessageBuilder().WithContent(content);
        if (buttons.Length > 0)
        {
            builder.AddActionRowComponent(buttons);
        }

        return Message(builder);
    }

    private static DiscordMessage Message(DiscordMessageBuilder builder)
    {
        DiscordMessage message = DiscordEventData.Create<DiscordMessage>();
        DiscordEventData.Set(message, "Content", builder.Content);
        DiscordEventData.Set(message, "Components", builder.Components);
        return message;
    }

    private static DiscordButtonComponent Button(string customId, string label) =>
        new(DiscordButtonStyle.Secondary, customId, label);

    private static DiscordButtonComponent[] GetButtons(DiscordMessageBuilder builder) =>
        builder
            .ComponentActionRows?.SelectMany(row => row.Components)
            .OfType<DiscordButtonComponent>()
            .ToArray() ?? [];

    private static DiscordRole Role(ulong id)
    {
        DiscordRole role = DiscordEventData.Create<DiscordRole>();
        DiscordEventData.Set(role, "Id", id);
        DiscordEventData.Set(role, "Name", "Role");
        return role;
    }
}
