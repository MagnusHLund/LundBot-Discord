namespace LundBot.Application.Features.Creators.Dtos
{
    public sealed record CreatorAdvertisementValidationDto(bool ShouldDelete, string? Reason)
    {
        public static CreatorAdvertisementValidationDto Accepted { get; } = new(false, null);
        public static CreatorAdvertisementValidationDto Ignored { get; } = new(false, null);

        public static CreatorAdvertisementValidationDto Rejected(string reason) => new(true, reason);
    }
}
