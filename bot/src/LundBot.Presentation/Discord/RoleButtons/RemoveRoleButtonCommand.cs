using System.ComponentModel;
using DSharpPlus;
using DSharpPlus.Commands;
using DSharpPlus.Commands.ContextChecks;
using DSharpPlus.Entities;
using LundBot.Presentation.Discord.Bot;
using LundBot.Presentation.Discord.Interactions;

namespace LundBot.Presentation.Discord.RoleButtons
{
    public sealed class RemoveRoleButtonCommand : AbstractBaseCommand
    {
        private readonly DiscordClient _discordClient;

        public RemoveRoleButtonCommand(
            IDiscordInteractionService discordInteractionService,
            DiscordClient discordClient
        )
            : base(discordInteractionService)
        {
            _discordClient = discordClient;
        }

        [Command("remove-role-assignment-button")]
        [Description("Removes a role assignment button from an existing message.")]
        [RequirePermissions(DiscordPermission.Administrator)]
        public async Task RemoveRoleAssignmentButtonAsync(
            CommandContext context,
            [Parameter("message_link")]
            [Description("The link to the message that the button will be removed from.")]
                DiscordMessage message,
            [Parameter("role")] [Description("The role assigned by the button to remove.")] DiscordRole role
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
                    "Discord only allows the bot to edit messages it sent, so a button can only be removed from a bot-authored message."
                );
                return;
            }

            if (
                !RoleAssignmentButtonMessageEditor.TryRemoveRoleButton(
                    message,
                    role,
                    out DiscordMessageBuilder? builder
                ) || builder is null
            )
            {
                await SendResponseAsync(context, "This message does not have a button for that role.");
                return;
            }

            await TaskWithErrorHandlingAsync(
                context,
                async () =>
                {
                    await message.ModifyAsync(builder);
                    return true;
                },
                $"Removed the button for {role.Mention} from the message."
            );
        }
    }
}
