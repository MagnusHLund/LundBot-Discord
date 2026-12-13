using LundBot.Domain.Creators;

namespace LundBot.Application.Features.Creators.Dtos
{
    public sealed record CreatorPublishedContentDto(
        CreatorPlatformEnum Platform,
        string ProviderAccountId,
        string Description
    );
}
