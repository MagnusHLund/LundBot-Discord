namespace LundBot.Application.Features.Creators.Dtos
{
    public sealed record CreatorAdvertisementValidationDto(
        bool ShouldDelete,
        string? Reason,
        bool ShouldRetry = false
    )
    {
        public static CreatorAdvertisementValidationDto Accepted { get; } = new(false, null);
        public static CreatorAdvertisementValidationDto Ignored { get; } = new(false, null);

        public static CreatorAdvertisementValidationDto Rejected(string reason) => new(true, reason);
        public static CreatorAdvertisementValidationDto Retry(string reason) => new(false, reason, true);
    }
}
