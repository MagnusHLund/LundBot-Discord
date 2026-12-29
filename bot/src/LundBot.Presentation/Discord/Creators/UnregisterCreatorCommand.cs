using System.ComponentModel;
using DSharpPlus.Commands;
using DSharpPlus.Entities;
using LundBot.Application.Features.Creators;
using LundBot.Domain.Creators;
using LundBot.Presentation.Discord.Bot;
using LundBot.Presentation.Discord.Interactions;

namespace LundBot.Presentation.Discord.Creators
{
    public sealed class UnregisterCreatorCommand : AbstractBaseCommand
    {
        private readonly ICreatorService _creatorService;

        public UnregisterCreatorCommand(
            IDiscordInteractionService discordInteractionService,
            ICreatorService creatorService
        )
            : base(discordInteractionService)
        {
            _creatorService = creatorService;
        }

        [Command("creator-unregister")]
        [Description("Removes your Twitch, YouTube, or Kick creator registration.")]
        public async Task UnregisterAsync(
            CommandContext context,
            [Parameter("platform")]
            [Description("The streaming platform to unregister.")]
                CreatorPlatformEnum platform
        )
        {
            if (!await IsCommandSentFromGuild(context))
            {
                return;
            }

            if (!Enum.IsDefined(platform))
            {
                await SendResponseAsync(context, "Choose Twitch, YouTube, or Kick as the platform.");
                return;
            }

            await TaskWithErrorHandlingAsync(
                context,
                () => _creatorService.UnregisterAsync(context.Guild!.Id, context.User.Id, platform),
                $"Your {platform} creator registration was removed."
            );
        }
    }
}
