namespace LundBot.Application.Features.Creators.Dtos
{
    public sealed record CreatorPublishedContentResolutionDto(
        CreatorPublishedContentResolutionStatusEnum Status,
        CreatorPublishedContentDto? Content
    )
    {
        public static CreatorPublishedContentResolutionDto Resolved(CreatorPublishedContentDto content) =>
            new(CreatorPublishedContentResolutionStatusEnum.Resolved, content);

        public static CreatorPublishedContentResolutionDto Invalid() =>
            new(CreatorPublishedContentResolutionStatusEnum.Invalid, null);

        public static CreatorPublishedContentResolutionDto Unavailable() =>
            new(CreatorPublishedContentResolutionStatusEnum.Unavailable, null);

        public static CreatorPublishedContentResolutionDto Incomplete(CreatorPublishedContentDto content) =>
            new(CreatorPublishedContentResolutionStatusEnum.Incomplete, content);
    }

    public enum CreatorPublishedContentResolutionStatusEnum
    {
        Resolved,
        Invalid,
        Unavailable,
        Incomplete,
    }
}
