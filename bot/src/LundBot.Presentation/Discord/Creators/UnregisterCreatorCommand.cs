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
        private readonly ILogger _logger = Log.ForContext<UnregisterCreatorCommand>();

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

            if (!await DeferResponseAsync(context))
            {
                return;
            }

            CreatorUnregistrationStatusEnum status;
            try
            {
                status = await _creatorService.UnregisterAsync(
                    context.Guild!.Id,
                    context.User.Id,
                    platform
                );
            }
            catch (Exception ex)
            {
                _logger.Error(
                    ex,
                    "Failed to unregister {Platform} creator account for Discord user {DiscordUserId}.",
                    platform,
                    context.User.Id
                );
                await EditResponseAsync(
                    context,
                    "I could not complete creator unregistration. The account or role may be partially removed; please try again or ask an administrator."
                );
                return;
            }
            string response = status switch
            {
                CreatorUnregistrationStatusEnum.Removed =>
                    $"Your {platform} creator registration was removed.",
                CreatorUnregistrationStatusEnum.RoleRemovalFailed =>
                    "Your creator account was removed, but Lundbot could not remove the Creator role. Ask an administrator to remove it manually or retry `/creator-unregister`.",
                _ => $"You do not have a registered {platform} creator account.",
            };
            await EditResponseAsync(context, response);
        }
    }
}
