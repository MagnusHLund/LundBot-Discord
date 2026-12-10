using DSharpPlus.Commands;
using LundBot.Presentation.Discord.Bot;
using LundBot.Presentation.Discord.Interactions;

namespace LundBot.IntegrationTests.Discord.Commands;

internal sealed class AbstractBaseCommandTestCommand : AbstractBaseCommand
{
    public AbstractBaseCommandTestCommand(IDiscordInteractionService interactionService)
        : base(interactionService) { }

    public Task ExecuteAsync(CommandContext context, Func<Task<bool>> action) =>
        TaskWithErrorHandlingAsync(context, action, "success", "failure");
}
