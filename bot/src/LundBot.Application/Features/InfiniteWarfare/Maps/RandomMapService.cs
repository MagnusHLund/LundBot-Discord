using LundBot.Domain.Common.Enums;

namespace LundBot.Application.Features.InfiniteWarfare.Maps
{
    public sealed class RandomMapService : IRandomMapService
    {
        public string GetRandomMap(InfiniteWarfareMapTypeEnum mapType = InfiniteWarfareMapTypeEnum.Zombies)
        {
            return mapType switch
            {
                InfiniteWarfareMapTypeEnum.Zombies => GetRandomZombiesMap(),
                InfiniteWarfareMapTypeEnum.Multiplayer => GetRandomMultiplayerMap(),
                _ => throw new ArgumentOutOfRangeException(),
            };
        }

        private static string GetRandomZombiesMap()
        {
            InfiniteWarfareZombiesMapsEnum[] maps = Enum.GetValues<InfiniteWarfareZombiesMapsEnum>();
            InfiniteWarfareZombiesMapsEnum randomMap = maps[Random.Shared.Next(maps.Length)];

            return randomMap switch
            {
                InfiniteWarfareZombiesMapsEnum.ZombiesInSpaceland => "Zombies In Spaceland",
                InfiniteWarfareZombiesMapsEnum.RaveInTheRedwoods => "Rave In The Redwoods",
                InfiniteWarfareZombiesMapsEnum.ShaolinShuffle => "Shaolin Shuffle",
                InfiniteWarfareZombiesMapsEnum.AttackOfTheRadioactiveThing => "Attack Of The Radioactive Thing",
                InfiniteWarfareZombiesMapsEnum.TheBeastFromBeyond => "The Beast From Beyond",
                _ => throw new ArgumentOutOfRangeException(),
            };
        }

        private static string GetRandomMultiplayerMap()
        {
            InfiniteWarfareMultiplayerMapsEnum[] maps = Enum.GetValues<InfiniteWarfareMultiplayerMapsEnum>();
            InfiniteWarfareMultiplayerMapsEnum randomMap = maps[Random.Shared.Next(maps.Length)];

            return randomMap switch
            {
                InfiniteWarfareMultiplayerMapsEnum.Breakout => "Breakout",
                InfiniteWarfareMultiplayerMapsEnum.Crusher => "Crusher",
                InfiniteWarfareMultiplayerMapsEnum.Frontier => "Frontier",
                InfiniteWarfareMultiplayerMapsEnum.Frost => "Frost",
                InfiniteWarfareMultiplayerMapsEnum.Genesis => "Genesis",
                InfiniteWarfareMultiplayerMapsEnum.Grounded => "Grounded",
                InfiniteWarfareMultiplayerMapsEnum.Mayday => "Mayday",
                InfiniteWarfareMultiplayerMapsEnum.Precinct => "Precinct",
                InfiniteWarfareMultiplayerMapsEnum.Retaliation => "Retaliation",
                InfiniteWarfareMultiplayerMapsEnum.Scorch => "Scorch",
                InfiniteWarfareMultiplayerMapsEnum.Skydock => "Skydock",
                InfiniteWarfareMultiplayerMapsEnum.Throwback => "Throwback",
                InfiniteWarfareMultiplayerMapsEnum.Dominion => "Dominion",
                InfiniteWarfareMultiplayerMapsEnum.Neon => "Neon",
                InfiniteWarfareMultiplayerMapsEnum.Noir => "Noir",
                InfiniteWarfareMultiplayerMapsEnum.Renaissance => "Renaissance",
                InfiniteWarfareMultiplayerMapsEnum.Archive => "Archive",
                InfiniteWarfareMultiplayerMapsEnum.Excess => "Excess",
                InfiniteWarfareMultiplayerMapsEnum.Scrap => "Scrap",
                InfiniteWarfareMultiplayerMapsEnum.Turista => "Turista",
                InfiniteWarfareMultiplayerMapsEnum.Bermuda => "Bermuda",
                InfiniteWarfareMultiplayerMapsEnum.Ember => "Ember",
                InfiniteWarfareMultiplayerMapsEnum.Fore => "Fore",
                InfiniteWarfareMultiplayerMapsEnum.Permafrost => "Permafrost",
                InfiniteWarfareMultiplayerMapsEnum.Altitude => "Altitude",
                InfiniteWarfareMultiplayerMapsEnum.Carnage => "Carnage",
                InfiniteWarfareMultiplayerMapsEnum.Depot22 => "Depot 22",
                InfiniteWarfareMultiplayerMapsEnum.Heartland => "Heartland",
                InfiniteWarfareMultiplayerMapsEnum.Terminal => "Terminal",
                _ => throw new ArgumentOutOfRangeException(),
            };
        }
    }
}
