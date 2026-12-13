using System.ComponentModel;
using DSharpPlus.Commands;
using DSharpPlus.Commands.ContextChecks;
using DSharpPlus.Entities;
using LundBot.Application.Features.Creators;
using LundBot.Presentation.Discord.Bot;
using LundBot.Presentation.Discord.Interactions;

namespace LundBot.Presentation.Discord.Creators
{
    public sealed class SetCreatorCooldownCommand : AbstractBaseCommand
    {
        private readonly ICreatorService _creatorService;

        public SetCreatorCooldownCommand(
            IDiscordInteractionService discordInteractionService,
            ICreatorService creatorService
        )
            : base(discordInteractionService)
        {
            _creatorService = creatorService;
        }

        [Command("set-creator-cooldown")]
        [Description("Changes how often each creator can advertise.")]
        [RequirePermissions(DiscordPermission.Administrator)]
        public async Task SetCooldownAsync(
            CommandContext context,
            [Parameter("hours")]
            [Description("Minimum time between advertisements, from 1 to 168 hours.")]
                int hours
        )
        {
            if (!await IsCommandSentFromGuild(context))
            {
                return;
            }
            if (hours is < 1 or > 168)
            {
                await SendResponseAsync(context, "The cooldown must be between 1 and 168 hours.");
                return;
            }

            await TaskWithErrorHandlingAsync(
                context,
                () => _creatorService.UpdateCooldownAsync(context.Guild!.Id, hours * 60),
                $"Creator advertising cooldown set to {hours} hour(s)."
            );
        }
    }
}
