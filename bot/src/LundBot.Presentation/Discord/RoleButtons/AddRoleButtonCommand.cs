using LundBot.Presentation.Discord.Bot;
using LundBot.Presentation.Discord.Interactions;

namespace LundBot.Presentation.Discord.RoleButtons
{
    public sealed class AddRoleButtonCommand : AbstractBaseCommand
    {
        public AddRoleButtonCommand(IDiscordInteractionService discordInteractionService)
            : base(discordInteractionService) { }
    }
}
