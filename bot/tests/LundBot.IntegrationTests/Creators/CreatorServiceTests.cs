using LundBot.Application.Discord.Channels;
using LundBot.Application.Discord.Invites;
using LundBot.Application.Discord.Roles;
using LundBot.Application.Features.Creators;
using LundBot.Application.Features.Creators.Dtos;
using LundBot.Domain.Creators;
using NSubstitute;
using Xunit;
using LundBot.Infrastructure.Creators;
using Microsoft.Extensions.Options;
using System.Net;
using System.Text;

namespace LundBot.IntegrationTests.Creators;

public sealed class CreatorServiceTests
{
    private const ulong GuildId = 1531717575338102913;
    private const ulong ChannelId = 1531717575338102914;
    private const ulong UserId = 1531717575338102915;
    private const string InviteCode = "creatorInvite";
    private const string VideoUrl = "https://youtu.be/videoId";

    private readonly ICreatorRepository _repository = Substitute.For<ICreatorRepository>();
    private readonly IDiscordChannelService _channelService = Substitute.For<IDiscordChannelService>();
    private readonly IDiscordInviteService _inviteService = Substitute.For<IDiscordInviteService>();
    private readonly IDiscordRoleService _roleService = Substitute.For<IDiscordRoleService>();
    private readonly ICreatorStreamingPlatformService _platformService = Substitute.For<ICreatorStreamingPlatformService>();

    [Fact]
    public async Task ValidateAdvertisementAsync_AcceptsRegisteredVideoWithCreatorInvite()
    {
        CreatorProfile profile = SetUpRegisteredCreator($"Description with https://discord.gg/{InviteCode}");
        _repository.TryRecordAdvertisementAsync(profile.Id, 1200, Arg.Any<DateTime>(), Arg.Any<ulong?>()).Returns(true);

        CreatorAdvertisementValidationDto result = await CreateService().ValidateAdvertisementAsync(
            GuildId,
            ChannelId,
            UserId,
            VideoUrl
        );

        Assert.False(result.ShouldDelete);
        await _repository.Received(1).TryRecordAdvertisementAsync(profile.Id, 1200, Arg.Any<DateTime>(), Arg.Any<ulong?>());
    }

    [Fact]
    public async Task ValidateAdvertisementAsync_RejectsVideoMissingCreatorInvite()
    {
        CreatorProfile profile = SetUpRegisteredCreator("Description without the invite");

        CreatorAdvertisementValidationDto result = await CreateService().ValidateAdvertisementAsync(
            GuildId,
            ChannelId,
            UserId,
            VideoUrl
        );

        Assert.True(result.ShouldDelete);
        Assert.NotNull(result.Reason);
        Assert.Contains("does not contain your personal Discord invite", result.Reason, StringComparison.OrdinalIgnoreCase);
        await _repository.DidNotReceive().TryRecordAdvertisementAsync(
            profile.Id,
            Arg.Any<int>(),
            Arg.Any<DateTime>(),
            Arg.Any<ulong?>()
        );
    }

    [Fact]
    public async Task ValidateAdvertisementAsync_KickIncompleteFallbackWithoutInviteRetries()
    {
        CreatorProfile profile = new(GuildId, UserId, InviteCode) { Id = 17 };
        CreatorAccount kick = new(
            profile.Id,
            GuildId,
            CreatorPlatformEnum.Kick,
            "1003814632",
            "mhlund",
            "https://kick.com/mhlund"
        );
        _repository.GetSettingsByGuildIdAsync(GuildId).Returns(
            new CreatorGuildSettings(GuildId, advertisingChannelId: ChannelId)
        );
        _repository.GetProfileAsync(GuildId, UserId).Returns(profile);
        _repository.GetAccountsForProfileAsync(profile.Id).Returns(
            (IReadOnlyList<CreatorAccount>)new[] { kick }
        );
        _platformService.ResolvePublishedContentAsync("https://kick.com/mhlund").Returns(
            CreatorPublishedContentResolutionDto.Incomplete(
                new CreatorPublishedContentDto(
                    CreatorPlatformEnum.Kick,
                    "mhlund",
                    "Public bio without the invite"
                )
            )
        );

        CreatorAdvertisementValidationDto result = await CreateService().ValidateAdvertisementAsync(
            GuildId,
            ChannelId,
            UserId,
            "https://kick.com/mhlund"
        );

        Assert.True(result.ShouldRetry);
        Assert.False(result.ShouldDelete);
    }

    [Fact]
    public async Task ValidateAdvertisementAsync_RejectsBareInviteCode()
    {
        CreatorProfile profile = SetUpRegisteredCreator($"Description with invite code {InviteCode}");

        CreatorAdvertisementValidationDto result = await CreateService().ValidateAdvertisementAsync(
            GuildId,
            ChannelId,
            UserId,
            VideoUrl
        );

        Assert.True(result.ShouldDelete);
        await _repository.DidNotReceive().TryRecordAdvertisementAsync(
            profile.Id,
            Arg.Any<int>(),
            Arg.Any<DateTime>(),
            Arg.Any<ulong?>()
        );
    }

    [Fact]
    public async Task ValidateAdvertisementAsync_RejectsInviteCodeWithWrongCase()
    {
        CreatorProfile profile = SetUpRegisteredCreator("Description with https://discord.gg/creatorinvite");

        CreatorAdvertisementValidationDto result = await CreateService().ValidateAdvertisementAsync(
            GuildId,
            ChannelId,
            UserId,
            VideoUrl
        );

        Assert.True(result.ShouldDelete);
        await _repository.DidNotReceive().TryRecordAdvertisementAsync(
            profile.Id,
            Arg.Any<int>(),
            Arg.Any<DateTime>(),
            Arg.Any<ulong?>()
        );
    }

    [Fact]
    public async Task ValidateAdvertisementAsync_RejectsContentFromAnUnregisteredProviderAccount()
    {
        CreatorProfile profile = SetUpRegisteredCreator($"Description with https://discord.gg/{InviteCode}");
        _platformService.ResolvePublishedContentAsync(VideoUrl).Returns(
            CreatorPublishedContentResolutionDto.Resolved(
                new CreatorPublishedContentDto(
                    CreatorPlatformEnum.YouTube,
                    "someOtherChannel",
                    $"Description with https://discord.gg/{InviteCode}"
                )
            )
        );

        CreatorAdvertisementValidationDto result = await CreateService().ValidateAdvertisementAsync(
            GuildId,
            ChannelId,
            UserId,
            VideoUrl
        );

        Assert.True(result.ShouldDelete);
        await _repository.DidNotReceive().TryRecordAdvertisementAsync(
            profile.Id,
            Arg.Any<int>(),
            Arg.Any<DateTime>(),
            Arg.Any<ulong?>()
        );
    }

    [Fact]
    public async Task ResolvePublishedContentAsync_KickUsesPublicProfileFallbackWhenApiIsBlocked()
    {
        const string html =
            """
            <html><head>
            <link rel="canonical" href="https://kick.com/mhlund"/>
            <script type="application/ld+json">{"@context":"https://schema.org","@graph":[{"@type":"ProfilePage","url":"https://kick.com/mhlund","description":"https://discord.gg/creatorInvite"},{"@type":"Person","url":"https://kick.com/mhlund","description":"https://discord.gg/creatorInvite"}]}</script>
            </head></html>
            """;
        KickFallbackHandler handler = new(html);
        HttpClient httpClient = new(handler);
        CreatorIntegrationsOptions options = new()
        {
            Kick = new LundBot.Application.Features.Creators.KickCreatorOptions
            {
                ClientId = "client",
                ClientSecret = "secret",
            },
        };
        CreatorStreamingPlatformService service = new(
            httpClient,
            Options.Create(options)
        );

        CreatorPublishedContentResolutionDto resolution =
            await service.ResolvePublishedContentAsync("https://kick.com/mhlund");

        Assert.Equal(CreatorPublishedContentResolutionStatusEnum.Incomplete, resolution.Status);
        Assert.NotNull(resolution.Content);
        Assert.Equal(CreatorPlatformEnum.Kick, resolution.Content.Platform);
        Assert.Equal("mhlund", resolution.Content.ProviderAccountId);
        Assert.Contains("discord.gg/creatorInvite", resolution.Content.Description);
    }

    [Fact]
    public async Task ResolvePublishedContentAsync_KickReadsCodeOnlyDiscordSocial()
    {
        const string html =
            """
            <script>window.__states={"data":{"user":{"bio":"","discord":"Wr8WNJXvD"}}}</script>
            """;
        KickFallbackHandler handler = new(html);
        HttpClient httpClient = new(handler);
        CreatorIntegrationsOptions options = new()
        {
            Kick = new LundBot.Application.Features.Creators.KickCreatorOptions
            {
                ClientId = "client",
                ClientSecret = "secret",
            },
        };
        CreatorStreamingPlatformService service = new(
            httpClient,
            Options.Create(options)
        );

        CreatorPublishedContentResolutionDto resolution =
            await service.ResolvePublishedContentAsync("https://kick.com/mhlund");

        Assert.Equal(CreatorPublishedContentResolutionStatusEnum.Incomplete, resolution.Status);
        Assert.NotNull(resolution.Content);
        Assert.Contains("https://discord.gg/Wr8WNJXvD", resolution.Content.Description);
    }

    [Fact]
    public async Task ResolvePublishedContentAsync_KickParsesJsonLdWithHtmlEncodedQuotes()
    {
        const string html =
            """
            <script type="application/ld+json">{"description":"Play &quot;CoD&quot; https://discord.gg/creatorInvite"}</script>
            """;
        KickFallbackHandler handler = new(html);
        HttpClient httpClient = new(handler);
        CreatorStreamingPlatformService service = new(
            httpClient,
            Options.Create(new CreatorIntegrationsOptions())
        );

        CreatorPublishedContentResolutionDto resolution =
            await service.ResolvePublishedContentAsync("https://kick.com/mhlund");

        Assert.Equal(CreatorPublishedContentResolutionStatusEnum.Incomplete, resolution.Status);
        Assert.NotNull(resolution.Content);
        Assert.Contains("Play \"CoD\"", resolution.Content.Description);
        Assert.Contains("discord.gg/creatorInvite", resolution.Content.Description);
    }

    [Fact]
    public async Task ValidateAdvertisementAsync_NumericKickFallbackSlugDoesNotMatchBroadcasterId()
    {
        CreatorProfile profile = new(GuildId, UserId, InviteCode) { Id = 17 };
        CreatorAccount kick = new(
            profile.Id,
            GuildId,
            CreatorPlatformEnum.Kick,
            "12345",
            "registered",
            "https://kick.com/registered"
        );
        _repository.GetSettingsByGuildIdAsync(GuildId).Returns(
            new CreatorGuildSettings(GuildId, advertisingChannelId: ChannelId)
        );
        _repository.GetProfileAsync(GuildId, UserId).Returns(profile);
        _repository.GetAccountsForProfileAsync(profile.Id).Returns(
            (IReadOnlyList<CreatorAccount>)new[] { kick }
        );
        _platformService.ResolvePublishedContentAsync("https://kick.com/12345").Returns(
            CreatorPublishedContentResolutionDto.Incomplete(
                new CreatorPublishedContentDto(
                    CreatorPlatformEnum.Kick,
                    "12345",
                    $"https://discord.gg/{InviteCode}"
                )
            )
        );

        CreatorAdvertisementValidationDto result = await CreateService().ValidateAdvertisementAsync(
            GuildId,
            ChannelId,
            UserId,
            "https://kick.com/12345"
        );

        Assert.True(result.ShouldRetry);
        Assert.False(result.ShouldDelete);
        await _repository.DidNotReceive().TryRecordAdvertisementAsync(
            profile.Id,
            Arg.Any<int>(),
            Arg.Any<DateTime>(),
            Arg.Any<ulong?>()
        );
    }

    [Fact]
    public async Task ValidateAdvertisementAsync_AcceptsKickSlugFallbackWhenApiIdUnavailable()
    {
        CreatorProfile profile = new(GuildId, UserId, InviteCode) { Id = 17 };
        CreatorAccount kick = new(
            profile.Id,
            GuildId,
            CreatorPlatformEnum.Kick,
            "1003814632",
            "mhlund",
            "https://kick.com/mhlund"
        );
        _repository.GetSettingsByGuildIdAsync(GuildId).Returns(
            new CreatorGuildSettings(GuildId, advertisingChannelId: ChannelId)
        );
        _repository.GetProfileAsync(GuildId, UserId).Returns(profile);
        _repository.GetAccountsForProfileAsync(profile.Id).Returns(
            (IReadOnlyList<CreatorAccount>)new[] { kick }
        );
        _repository.TryRecordAdvertisementAsync(profile.Id, 1200, Arg.Any<DateTime>(), Arg.Any<ulong?>())
            .Returns(true);
        _platformService.ResolvePublishedContentAsync("https://kick.com/mhlund").Returns(
            CreatorPublishedContentResolutionDto.Resolved(
                new CreatorPublishedContentDto(
                    CreatorPlatformEnum.Kick,
                    "mhlund",
                    $"Profile description with https://discord.gg/{InviteCode}"
                )
            )
        );

        CreatorAdvertisementValidationDto result = await CreateService().ValidateAdvertisementAsync(
            GuildId,
            ChannelId,
            UserId,
            "https://kick.com/mhlund"
        );

        Assert.False(result.ShouldDelete);
    }

    [Fact]
    public async Task ValidateAdvertisementAsync_RejectsPostsDuringCreatorCooldownWithoutProviderLookup()
    {
        CreatorProfile profile = SetUpRegisteredCreator("Description with invite");
        profile.LastAdvertisedAtUtc = DateTime.UtcNow.AddMinutes(-10);

        CreatorAdvertisementValidationDto result = await CreateService().ValidateAdvertisementAsync(
            GuildId,
            ChannelId,
            UserId,
            VideoUrl
        );

        Assert.True(result.ShouldDelete);
        Assert.Contains("advertised recently", result.Reason ?? string.Empty, StringComparison.OrdinalIgnoreCase);
        await _platformService.DidNotReceive().ResolvePublishedContentAsync(Arg.Any<string>());
        await _repository.DidNotReceive().TryRecordAdvertisementAsync(
            profile.Id,
            Arg.Any<int>(),
            Arg.Any<DateTime>(),
            Arg.Any<ulong?>()
        );
    }

    [Fact]
    public async Task ValidateAdvertisementAsync_IgnoresMessagesOutsideConfiguredAdvertisingChannel()
    {
        _repository.GetSettingsByGuildIdAsync(GuildId).Returns(
            new CreatorGuildSettings(GuildId, advertisingChannelId: ChannelId + 1)
        );

        CreatorAdvertisementValidationDto result = await CreateService().ValidateAdvertisementAsync(
            GuildId,
            ChannelId,
            UserId,
            "anything"
        );

        Assert.False(result.ShouldDelete);
        Assert.Null(result.Reason);
    }

    [Fact]
    public async Task RegisterAsync_AddsTwitchToExistingYouTubeProfileAndPreservesInvite()
    {
        CreatorProfile profile = new(GuildId, UserId, InviteCode) { Id = 17 };
        CreatorAccount youtube = new(
            profile.Id,
            GuildId,
            CreatorPlatformEnum.YouTube,
            "youtubeChannelId",
            "YouTube Creator",
            "https://www.youtube.com/channel/youtubeChannelId"
        );
        CreatorProviderAccountDto twitch = new(
            CreatorPlatformEnum.Twitch,
            "108518325",
            "magnessdk",
            "https://www.twitch.tv/magnessdk"
        );

        _repository.GetSettingsByGuildIdAsync(GuildId).Returns(
            new CreatorGuildSettings(GuildId, advertisingChannelId: ChannelId)
        );
        _repository.GetProfileAsync(GuildId, UserId).Returns(profile);
        _repository.GetAccountsForProfileAsync(profile.Id).Returns(
            (IReadOnlyList<CreatorAccount>)new[] { youtube }
        );
        _repository.GetAccountsForProviderAsync(CreatorPlatformEnum.Twitch, twitch.ProviderAccountId)
            .Returns((IReadOnlyList<CreatorAccount>)Array.Empty<CreatorAccount>());
        _repository.RegisterAccountAsync(GuildId, UserId, InviteCode, twitch)
            .Returns(CreatorRegistrationStatusEnum.Registered);
        _platformService.IsConfiguredForAccountResolution(CreatorPlatformEnum.Twitch).Returns(true);
        _platformService.ResolveAccountAsync(CreatorPlatformEnum.Twitch, twitch.AccountUrl)
            .Returns(twitch);
        _inviteService.GetInviteAsync(InviteCode).Returns(
            new DiscordInviteLookupDto(
                DiscordInviteLookupStatusEnum.Found,
                new DiscordInviteDto(
                    InviteCode,
                    0,
                    null,
                    GuildId,
                    maxAge: 0,
                    expiresAt: null,
                    isRevoked: false
                )
            )
        );

        CreatorRegistrationResultDto result = await CreateService().RegisterAsync(
            GuildId,
            UserId,
            CreatorPlatformEnum.Twitch,
            twitch.AccountUrl
        );

        Assert.Equal(CreatorRegistrationStatusEnum.Registered, result.Status);
        Assert.Equal($"https://discord.gg/{InviteCode}", result.InviteUrl);
        await _repository.Received(1).RegisterAccountAsync(GuildId, UserId, InviteCode, twitch);
        await _inviteService.DidNotReceive().CreateNonExpiringUniqueInviteAsync(
            Arg.Any<ulong>(),
            Arg.Any<string>()
        );
    }

    [Fact]
    public async Task ConfigureAdvertisingChannelAsync_RejectsChannelWithoutManageMessagesPermission()
    {
        _channelService.GetChannelAsync(ChannelId).Returns(
            new DiscordChannelDto(ChannelId, GuildId, canSendMessages: true, canCreateInvites: true, canManageMessages: false)
        );

        CreatorAdvertisingChannelConfigurationResultEnum result = await CreateService().ConfigureAdvertisingChannelAsync(
            GuildId,
            ChannelId
        );

        Assert.Equal(CreatorAdvertisingChannelConfigurationResultEnum.InvalidChannel, result);
        await _repository.DidNotReceive().SaveAdvertisingChannelIdAsync(Arg.Any<ulong>(), Arg.Any<ulong>());
    }

    private CreatorProfile SetUpRegisteredCreator(string description)
    {
        CreatorProfile profile = new(GuildId, UserId, InviteCode) { Id = 17 };
        CreatorAccount account = new(
            profile.Id,
            GuildId,
            CreatorPlatformEnum.YouTube,
            "youtubeChannelId",
            "Creator",
            "https://www.youtube.com/channel/youtubeChannelId"
        );
        _repository.GetSettingsByGuildIdAsync(GuildId).Returns(
            new CreatorGuildSettings(GuildId, advertisingChannelId: ChannelId)
        );
        _repository.GetProfileAsync(GuildId, UserId).Returns(profile);
        _repository.GetAccountsForProfileAsync(profile.Id).Returns((IReadOnlyList<CreatorAccount>)new[] { account });
        _platformService.ResolvePublishedContentAsync(VideoUrl).Returns(
            CreatorPublishedContentResolutionDto.Resolved(
                new CreatorPublishedContentDto(CreatorPlatformEnum.YouTube, account.ProviderAccountId, description)
            )
        );
        return profile;
    }

    private CreatorService CreateService() =>
        new(_repository, _channelService, _inviteService, _roleService, _platformService);

    private sealed class KickFallbackHandler : HttpMessageHandler
    {
        private readonly string _html;

        public KickFallbackHandler(string html)
        {
            _html = html;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            if (request.RequestUri?.Host == "kick.com")
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(_html, Encoding.UTF8, "text/html"),
                });
            }
            if (request.RequestUri?.Host == "id.kick.com")
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        """{"access_token":"test-token","expires_in":3600}""",
                        Encoding.UTF8,
                        "application/json"
                    ),
                });
            }
            if (request.RequestUri?.Host == "api.kick.com")
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Forbidden)
                {
                    Content = new StringContent("error code: 1010", Encoding.UTF8, "text/plain"),
                });
            }
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }
    }
}
