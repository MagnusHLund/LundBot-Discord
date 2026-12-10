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
    public sealed class PostMessageCommand : AbstractMessageCommand
    {
        public PostMessageCommand(
            IDiscordInteractionService discordInteractionService,
            IDiscordMessageService discordMessageService,
            DiscordClient discordClient
        )
            : base(discordInteractionService, discordMessageService, discordClient) { }

        [Command("post-message")]
        [Description("Posts a message as LundBot.")]
        [RequirePermissions(DiscordPermission.Administrator)]
        public async Task PostMessageAsync(
            CommandContext context,
            [Parameter("channel")]
            [Description("The channel where LundBot will post the message.")]
                DiscordChannel channel,
            [Parameter("content")]
            [Description("The message content (up to 2000 characters).")]
            [MinMaxLength(1, 2000)]
                string content
        )
        {
            if (!await IsCommandSentFromGuild(context))
            {
                return;
            }

            if (channel.GuildId != context.Guild!.Id)
            {
                await SendResponseAsync(context, "The channel must be in this server.");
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
                    await _discordMessageService.SendMessageAsync(
                        channel.Id,
                        new DiscordMessageBuilderDto(content)
                    ) is not null,
                $"Message posted in {channel.Mention}."
            );
        }
    }
}
