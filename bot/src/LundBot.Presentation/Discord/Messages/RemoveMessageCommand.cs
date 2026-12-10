using System.ComponentModel;
using DSharpPlus;
using DSharpPlus.Commands;
using DSharpPlus.Commands.ContextChecks;
using DSharpPlus.Entities;
using LundBot.Application.Discord.Messages;
using LundBot.Presentation.Discord.Interactions;

namespace LundBot.Presentation.Discord.Messages
{
    public sealed class RemoveMessageCommand : AbstractMessageCommand
    {
        public RemoveMessageCommand(
            IDiscordInteractionService discordInteractionService,
            IDiscordMessageService discordMessageService,
            DiscordClient discordClient
        )
            : base(discordInteractionService, discordMessageService, discordClient) { }

        [Command("remove-message")]
        [Description("Removes a message posted by LundBot.")]
        [RequirePermissions(DiscordPermission.Administrator)]
        public async Task RemoveMessageAsync(
            CommandContext context,
            [Parameter("message")]
            [Description("The link to the LundBot message to remove.")]
                DiscordMessage message,
            [Parameter("confirm")]
            [Description("Confirm that the message should be deleted.")]
                bool confirm
        )
        {
            if (!await IsCommandSentFromGuild(context))
            {
                return;
            }

            if (!IsMessageInGuildAndAuthoredByBot(context, message))
            {
                await SendResponseAsync(
                    context,
                    "The message must be in this server and must have been sent by LundBot."
                );
                return;
            }

            if (!confirm)
            {
                await SendResponseAsync(
                    context,
                    "You must confirm the removal by setting the 'Confirm' option to true."
                );
                return;
            }

            await TaskWithErrorHandlingAsync(
                context,
                () => _discordMessageService.DeleteMessageAsync(message.Id, message.ChannelId),
                "Message removed successfully."
            );
        }
    }
}
