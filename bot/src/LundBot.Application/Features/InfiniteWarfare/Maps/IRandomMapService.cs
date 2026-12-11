using LundBot.Domain.Common.Enums;

namespace LundBot.Application.Features.InfiniteWarfare.Maps
{
    public interface IRandomMapService
    {
        string GetRandomMap(InfiniteWarfareMapTypeEnum mapType = InfiniteWarfareMapTypeEnum.Zombies);
    }
}
