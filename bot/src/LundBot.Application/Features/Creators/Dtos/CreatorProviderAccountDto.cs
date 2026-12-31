using LundBot.Domain.Creators;

namespace LundBot.Application.Features.Creators.Dtos
{
    public sealed record CreatorProviderAccountDto(
        CreatorPlatformEnum Platform,
        string ProviderAccountId,
        string DisplayName,
        string AccountUrl
    );
}
