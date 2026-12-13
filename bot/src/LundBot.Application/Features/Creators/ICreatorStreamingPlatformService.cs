using LundBot.Domain.Creators;
using LundBot.Application.Features.Creators.Dtos;

namespace LundBot.Application.Features.Creators
{
    public interface ICreatorStreamingPlatformService
    {
        bool IsConfiguredForAccountResolution(CreatorPlatformEnum platform);
        Task<CreatorProviderAccountDto?> ResolveAccountAsync(CreatorPlatformEnum platform, string input);
        Task<CreatorPublishedContentDto?> ResolvePublishedContentAsync(string url);
    }
}
