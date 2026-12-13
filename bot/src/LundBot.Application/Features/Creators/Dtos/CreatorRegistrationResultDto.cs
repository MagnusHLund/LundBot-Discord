namespace LundBot.Application.Features.Creators.Dtos
{
    public sealed record CreatorRegistrationResultDto(
        CreatorRegistrationStatusEnum Status,
        string? InviteUrl = null,
        string? AccountDisplayName = null,
        bool RoleAssigned = true
    );
}
