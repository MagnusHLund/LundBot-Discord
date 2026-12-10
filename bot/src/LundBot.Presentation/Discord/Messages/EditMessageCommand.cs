using System.ComponentModel;
using DSharpPlus;
using DSharpPlus.Commands;
using DSharpPlus.Commands.ArgumentModifiers;
using DSharpPlus.Commands.ContextChecks;
using DSharpPlus.Entities;
using LundBot.Application.Discord.Messages;
using LundBot.Presentation.Discord.Interactions;

namespace LundBot.Presentation.Discord.Messages
{
    public sealed class EditMessageCommand : AbstractMessageCommand
    {
        public EditMessageCommand(
            IDiscordInteractionService discordInteractionService,
            IDiscordMessageService discordMessageService,
            DiscordClient discordClient
        )
            : base(discordInteractionService, discordMessageService, discordClient) { }

        [Command("edit-message")]
        [Description("Edits a message posted by LundBot.")]
        [RequirePermissions(DiscordPermission.Administrator)]
        public async Task EditMessageAsync(
            CommandContext context,
            [Parameter("message link")]
            [Description("The link to the LundBot message to edit.")]
                DiscordMessage message,
            [Parameter("content")]
            [Description("The new message content (up to 2000 characters).")]
            [MinMaxLength(1, 2000)]
                string content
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

            content = content.Trim();
            if (content.Length is < 1 or > 2000)
            {
                await SendResponseAsync(context, "The message must contain between 1 and 2000 characters.");
                return;
            }

            await TaskWithErrorHandlingAsync(
                context,
                async () =>
                    await _discordMessageService.ModifyMessageAsync(message.Id, message.ChannelId, content) is not null,
                "Message edited successfully."
            );
        }
    }
}
