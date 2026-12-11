using LundBot.Application.Features.InfiniteWarfare.Maps;
using LundBot.Domain.Common.Enums;
using Xunit;

namespace LundBot.IntegrationTests.Discord.Commands;

public sealed class RandomMapServiceTests
{
    private static readonly HashSet<string> _zombiesMaps =
    [
        "Zombies In Spaceland",
        "Rave In The Redwoods",
        "Shaolin Shuffle",
        "Attack Of The Radioactive Thing",
        "The Beast From Beyond",
    ];

    private static readonly HashSet<string> _multiplayerMaps =
    [
        "Breakout",
        "Crusher",
        "Frontier",
        "Frost",
        "Genesis",
        "Grounded",
        "Mayday",
        "Precinct",
        "Retaliation",
        "Scorch",
        "Skydock",
        "Throwback",
        "Dominion",
        "Neon",
        "Noir",
        "Renaissance",
        "Archive",
        "Excess",
        "Scrap",
        "Turista",
        "Bermuda",
        "Ember",
        "Fore",
        "Permafrost",
        "Altitude",
        "Carnage",
        "Depot 22",
        "Heartland",
        "Terminal",
    ];

    [Fact]
    public void Default_selection_returns_a_zombies_map()
    {
        RandomMapService service = new();

        for (int i = 0; i < 100; i++)
        {
            Assert.Contains(service.GetRandomMap(), _zombiesMaps);
        }
    }

    [Fact]
    public void Multiplayer_selection_returns_a_multiplayer_map()
    {
        RandomMapService service = new();

        for (int i = 0; i < 100; i++)
        {
            Assert.Contains(service.GetRandomMap(InfiniteWarfareMapTypeEnum.Multiplayer), _multiplayerMaps);
        }
    }
}
