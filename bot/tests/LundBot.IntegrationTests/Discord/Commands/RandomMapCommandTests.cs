using DSharpPlus.Commands;
using LundBot.Application.Features.InfiniteWarfare.Maps;
using LundBot.Domain.Common.Enums;
using LundBot.Presentation.Discord.InfiniteWarfare.Maps;
using NSubstitute;
using Xunit;

namespace LundBot.IntegrationTests.Discord.Commands;

public sealed class RandomMapCommandTests
{
    [Fact]
    public async Task RandomMap_sends_selected_map_privately()
    {
        CommandContext context = DiscordCommandTestDoubles.CreateContext();
        var interactionService = DiscordCommandTestDoubles.CreateInteractionService();
        IRandomMapService randomMapService = Substitute.For<IRandomMapService>();
        randomMapService.GetRandomMap().Returns("Shipment");
        RandomMapCommand command = new RandomMapCommand(interactionService, randomMapService);

        await command.RandomMapAsync(context);

        await interactionService.Received(1).SendResponseAsync(Arg.Any<CommandContext>(), "Random map: Shipment", true);
    }

    [Fact]
    public async Task RandomMap_uses_the_selected_map_type()
    {
        CommandContext context = DiscordCommandTestDoubles.CreateContext();
        var interactionService = DiscordCommandTestDoubles.CreateInteractionService();
        IRandomMapService randomMapService = Substitute.For<IRandomMapService>();
        randomMapService.GetRandomMap(InfiniteWarfareMapTypeEnum.Multiplayer).Returns("Terminal");
        RandomMapCommand command = new(interactionService, randomMapService);

        await command.RandomMapAsync(context, InfiniteWarfareMapTypeEnum.Multiplayer);

        randomMapService.Received(1).GetRandomMap(InfiniteWarfareMapTypeEnum.Multiplayer);
        await interactionService.Received(1).SendResponseAsync(
            Arg.Any<CommandContext>(),
            "Random map: Terminal",
            true
        );
    }

    [Fact]
    public async Task RandomMap_sends_selected_map_publicly_when_requested()
    {
        CommandContext context = DiscordCommandTestDoubles.CreateContext();
        var interactionService = DiscordCommandTestDoubles.CreateInteractionService();
        IRandomMapService randomMapService = Substitute.For<IRandomMapService>();
        randomMapService.GetRandomMap().Returns("Shipment");
        RandomMapCommand command = new RandomMapCommand(interactionService, randomMapService);

        await command.RandomMapAsync(context, showOnlyToUser: false);

        await interactionService
            .Received(1)
            .SendResponseAsync(Arg.Any<CommandContext>(), "Random map: Shipment", false);
    }

    [Fact]
    public async Task RandomMap_reports_safe_error_privately_when_public_response_requested()
    {
        CommandContext context = DiscordCommandTestDoubles.CreateContext();
        var interactionService = DiscordCommandTestDoubles.CreateInteractionService();
        IRandomMapService randomMapService = Substitute.For<IRandomMapService>();
        randomMapService.GetRandomMap().Returns(_ => throw new InvalidOperationException("Map unavailable"));
        RandomMapCommand command = new RandomMapCommand(interactionService, randomMapService);

        await command.RandomMapAsync(context, showOnlyToUser: false);

        await interactionService
            .Received(1)
            .SendResponseAsync(Arg.Any<CommandContext>(), "An error occurred while selecting a random map.", true);
    }
}
