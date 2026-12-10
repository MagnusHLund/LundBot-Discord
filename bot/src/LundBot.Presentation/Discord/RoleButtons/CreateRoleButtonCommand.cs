using System.ComponentModel;
using DSharpPlus;
using DSharpPlus.Commands;
using DSharpPlus.Commands.ArgumentModifiers;
using DSharpPlus.Commands.ContextChecks;
using DSharpPlus.Entities;
using LundBot.Presentation.Discord.Bot;
using LundBot.Presentation.Discord.Interactions;

namespace LundBot.Presentation.Discord.RoleButtons
{
    public sealed class CreateRoleButtonCommand : AbstractBaseCommand
    {
        private readonly DiscordClient _discordClient;

        public CreateRoleButtonCommand(
            IDiscordInteractionService discordInteractionService,
            DiscordClient discordClient
        )
            : base(discordInteractionService)
        {
            _discordClient = discordClient;
        }

        [Command("create-role-assignment-button")]
        [Description("Adds a role assignment button to an existing message.")]
        [RequirePermissions(DiscordPermission.Administrator)]
        public async Task AddRoleAssignmentButtonAsync(
            CommandContext context,
            [Parameter("message link")]
            [Description("The link to the message that the button will be attached to.")]
                DiscordMessage message,
            [Parameter("label")]
            [Description("The text to display on the button (1 to 80 characters).")]
            [MinMaxLength(1, 80)]
                string label,
            [Parameter("role")] [Description("The role that the button will assign to users.")] DiscordRole role
        )
        {
            if (!await IsCommandSentFromGuild(context))
            {
                return;
            }

            DiscordGuild guild = context.Guild!;

            if (message.Channel?.GuildId != guild.Id)
            {
                await SendResponseAsync(context, "The message must be from this server.");
                return;
            }

            if (message.Author?.Id != _discordClient.CurrentUser.Id)
            {
                await SendResponseAsync(
                    context,
                    "Discord only allows the bot to edit messages it sent, so a button can only be attached to a bot-authored message."
                );
                return;
            }

            label = label.Trim();
            if (string.IsNullOrWhiteSpace(label) || label.Length > 80)
            {
                await SendResponseAsync(context, "The button label must contain between 1 and 80 characters.");
                return;
            }

            if (
                role.Id == guild.Id
                || role.IsManaged
                || role.Permissions.HasPermission(DiscordPermission.Administrator)
            )
            {
                await SendResponseAsync(context, "This role cannot be assigned by a role button.");
                return;
            }

            DiscordMember botMember = guild.CurrentMember;
            if (!botMember.Permissions.HasPermission(DiscordPermission.ManageRoles))
            {
                await SendResponseAsync(context, "The bot needs the Manage Roles permission to assign roles.");
                return;
            }

            if (role.Position >= botMember.Roles.Max(botRole => botRole.Position))
            {
                await SendResponseAsync(context, "The role must be below the bot's highest role.");
                return;
            }

            if (
                !RoleAssignmentButtonMessageEditor.TryAddRoleButton(
                    message,
                    role,
                    label,
                    out DiscordMessageBuilder? builder
                ) || builder is null
            )
            {
                await SendResponseAsync(
                    context,
                    "This message already has a button for that role or has no room for another button."
                );
                return;
            }

            await TaskWithErrorHandlingAsync(
                context,
                async () =>
                {
                    await message.ModifyAsync(builder);
                    return true;
                },
                $"Added the \"{label}\" button for {role.Mention} to the message."
            );
        }
    }
}
