using System.Net;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace LundBot.IntegrationTests.Api;

public sealed class MemberLeaveChannelEndpointIntegrationTests : ApiIntegrationTestBase
{
    [Fact]
    public async Task CreateChannel_requires_authentication()
    {
        using HttpResponseMessage response = await SendJsonAsync(
            HttpMethod.Post,
            "/api/memberleave/create-channel",
            new { guildId = ApiTestIds.GuildId, channelId = ApiTestIds.ChannelId }
        );

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateChannel_persists_separate_channels_for_multiple_guilds()
    {
        ulong secondGuildId = ApiTestIds.GuildId + 1;
        using HttpResponseMessage firstResponse = await SendAuthorizedJsonAsync(
            HttpMethod.Post,
            "/api/memberleave/create-channel",
            new { guildId = ApiTestIds.GuildId, channelId = ApiTestIds.ChannelId }
        );
        using HttpResponseMessage secondResponse = await SendAuthorizedJsonAsync(
            HttpMethod.Post,
            "/api/memberleave/create-channel",
            new { guildId = secondGuildId, channelId = ApiTestIds.ChannelId + 1 }
        );

        Assert.Equal(HttpStatusCode.NoContent, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, secondResponse.StatusCode);
        Dictionary<ulong, ulong> configuredChannels = await Host.WithDbContextAsync(db =>
            db.MemberLeaveChannels.ToDictionaryAsync(channel => channel.GuildId, channel => channel.ChannelId)
        );

        Assert.Equal(ApiTestIds.ChannelId, configuredChannels[ApiTestIds.GuildId]);
        Assert.Equal(ApiTestIds.ChannelId + 1, configuredChannels[secondGuildId]);
    }

    [Fact]
    public async Task CreateChannel_reports_duplicate_guild()
    {
        await ApiTestData.SeedMemberLeaveChannelAsync(Host, ApiTestIds.GuildId, ApiTestIds.ChannelId);

        using HttpResponseMessage response = await SendAuthorizedJsonAsync(
            HttpMethod.Post,
            "/api/memberleave/create-channel",
            new { guildId = ApiTestIds.GuildId, channelId = ApiTestIds.ChannelId }
        );

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task CreateChannel_rejects_a_channel_from_another_guild()
    {
        using HttpResponseMessage response = await SendAuthorizedJsonAsync(
            HttpMethod.Post,
            "/api/memberleave/create-channel",
            new { guildId = ApiTestIds.GuildId, channelId = ApiTestIds.ChannelId + 1 }
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, await ApiTestData.CountMemberLeaveChannelsAsync(Host, ApiTestIds.GuildId));
    }

    [Fact]
    public async Task CreateChannel_rejects_a_channel_that_cannot_be_resolved()
    {
        using HttpResponseMessage response = await SendAuthorizedJsonAsync(
            HttpMethod.Post,
            "/api/memberleave/create-channel",
            new { guildId = ApiTestIds.GuildId, channelId = ApiTestIds.ChannelId + 3 }
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, await ApiTestData.CountMemberLeaveChannelsAsync(Host, ApiTestIds.GuildId));
    }

    [Fact]
    public async Task CreateChannel_rejects_a_channel_that_cannot_receive_messages()
    {
        using HttpResponseMessage response = await SendAuthorizedJsonAsync(
            HttpMethod.Post,
            "/api/memberleave/create-channel",
            new { guildId = ApiTestIds.GuildId, channelId = ApiTestIds.ChannelId + 2 }
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, await ApiTestData.CountMemberLeaveChannelsAsync(Host, ApiTestIds.GuildId));
    }

    [Fact]
    public async Task RemoveChannel_deletes_existing_channel()
    {
        await ApiTestData.SeedMemberLeaveChannelAsync(Host, ApiTestIds.GuildId, ApiTestIds.ChannelId);

        using HttpResponseMessage response = await SendAuthorizedAsync(
            HttpMethod.Delete,
            $"/api/memberleave/remove-channel/{ApiTestIds.GuildId}"
        );

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Equal(0, await ApiTestData.CountMemberLeaveChannelsAsync(Host, ApiTestIds.GuildId));

        using HttpResponseMessage repeatedResponse = await SendAuthorizedAsync(
            HttpMethod.Delete,
            $"/api/memberleave/remove-channel/{ApiTestIds.GuildId}"
        );

        Assert.Equal(HttpStatusCode.NoContent, repeatedResponse.StatusCode);
    }

    [Fact]
    public async Task RemoveChannel_returns_no_content_when_guild_is_not_configured()
    {
        using HttpResponseMessage response = await SendAuthorizedAsync(
            HttpMethod.Delete,
            $"/api/memberleave/remove-channel/{ApiTestIds.GuildId}"
        );

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
    }
}
