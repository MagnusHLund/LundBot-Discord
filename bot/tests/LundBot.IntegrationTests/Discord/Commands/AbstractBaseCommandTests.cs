using DSharpPlus.Commands;
using LundBot.IntegrationTests.Discord.Events.Support;
using LundBot.Presentation.Discord.Bot;
using LundBot.Presentation.Discord.Interactions;
using NSubstitute;
using Serilog.Events;
using Xunit;

namespace LundBot.IntegrationTests.Discord.Commands;

public sealed class AbstractBaseCommandTests : DiscordEventTestBase
{
    [Fact]
    public async Task Action_exception_is_logged_before_generic_error_response()
    {
        Host.Interactions.DeferResponseAsync(Arg.Any<CommandContext>()).Returns(Task.FromResult(true));
        InvalidOperationException exception = new InvalidOperationException("Discord unavailable");
        AbstractBaseCommandTestCommand command = new AbstractBaseCommandTestCommand(Host.Interactions);

        await command.ExecuteAsync(DiscordEventData.Context(), () => Task.FromException<bool>(exception));

        Assert.Contains(
            Host.Logs.Events,
            entry => entry.Level == LogEventLevel.Error && ReferenceEquals(entry.Exception, exception)
        );
    }

}
