using DSharpPlus;
using DSharpPlus.Commands;
using DSharpPlus.Entities;
using LundBot.Application.Discord.Messages;
using LundBot.Presentation.Discord.Bot;
using LundBot.Presentation.Discord.Interactions;

namespace LundBot.Presentation.Discord.Messages
{
    public abstract class AbstractMessageCommand : AbstractBaseCommand
    {
        protected readonly IDiscordMessageService _discordMessageService;
        private readonly DiscordClient _discordClient;

        protected AbstractMessageCommand(
            IDiscordInteractionService discordInteractionService,
            IDiscordMessageService discordMessageService,
            DiscordClient discordClient
        )
            : base(discordInteractionService)
        {
            _discordMessageService = discordMessageService;
            _discordClient = discordClient;
        }

        private protected bool IsMessageInGuildAndAuthoredByBot(CommandContext context, DiscordMessage message) =>
            message.Channel?.GuildId == context.Guild?.Id && message.Author?.Id == _discordClient.CurrentUser?.Id;
    }
}
