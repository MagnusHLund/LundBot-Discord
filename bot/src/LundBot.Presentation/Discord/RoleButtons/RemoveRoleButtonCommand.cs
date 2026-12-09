using LundBot.Presentation.Discord.Bot;
using LundBot.Presentation.Discord.Interactions;

namespace LundBot.Presentation.Discord.RoleButtons
{
    public sealed class RemoveRoleButtonCommand : AbstractBaseCommand
    {
        public RemoveRoleButtonCommand(IDiscordInteractionService discordInteractionService)
            : base(discordInteractionService) { }
    }
}
