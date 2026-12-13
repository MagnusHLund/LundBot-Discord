namespace LundBot.Application.Features.Creators
{
    public sealed class CreatorIntegrationsOptions
    {
        public TwitchCreatorOptions Twitch { get; set; } = new();
        public YouTubeCreatorOptions YouTube { get; set; } = new();
        public KickCreatorOptions Kick { get; set; } = new();
    }
}
