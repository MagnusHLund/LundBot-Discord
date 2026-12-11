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
    public sealed class PostForumCommand : AbstractMessageCommand
    {
        public PostForumCommand(
            IDiscordInteractionService discordInteractionService,
            IDiscordMessageService discordMessageService,
            DiscordClient discordClient
        )
            : base(discordInteractionService, discordMessageService, discordClient) { }

        [Command("post-forum")]
        [Description("Creates a forum post as LundBot.")]
        [RequirePermissions(DiscordPermission.Administrator)]
        public async Task PostForumAsync(
            CommandContext context,
            [Parameter("forum")]
            [Description("The forum where LundBot will create the post.")]
            [ChannelTypes(DiscordChannelType.GuildForum)]
                DiscordChannel forum,
            [Parameter("title")]
            [Description("The post title (up to 100 characters).")]
            [MinMaxLength(1, 100)]
                string title,
            [Parameter("content")]
            [Description("The post content (up to 2000 characters).")]
            [MinMaxLength(1, 2000)]
                string content
        )
        {
            if (!await IsCommandSentFromGuild(context))
            {
                return;
            }

            if (forum.GuildId != context.Guild!.Id)
            {
                await SendResponseAsync(context, "The forum must be in this server.");
                return;
            }

            title = title.Trim();
            content = content.Trim();
            if (title.Length is < 1 or > 100)
            {
                await SendResponseAsync(context, "The title must contain between 1 and 100 characters.");
                return;
            }

            if (content.Length is < 1 or > 2000)
            {
                await SendResponseAsync(context, "The post content must contain between 1 and 2000 characters.");
                return;
            }

            await TaskWithErrorHandlingAsync(
                context,
                async () => await _discordMessageService.CreateForumPostAsync(forum.Id, title, content) is not null,
                $"Forum post created in {forum.Mention}."
            );
        }
    }
}
