using System.Net;

namespace LundBot.IntegrationTests.Discord.Events.Support;

internal sealed class OfflineInteractionTransport : HttpMessageHandler
{
    public List<string> Requests { get; } = [];
    public bool RejectRequests { get; set; }
    public bool RejectRoleChanges { get; set; }

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        if (
            request.Method != HttpMethod.Post
            || request.RequestUri?.AbsolutePath.Contains("/interactions/", StringComparison.Ordinal) != true
        )
        {
            string path = request.RequestUri?.AbsolutePath ?? string.Empty;
            if (
                request.Method == HttpMethod.Get
                && path.EndsWith(
                    $"/guilds/{DiscordEventData.GuildId}/members/{DiscordEventData.UserId}",
                    StringComparison.Ordinal
                )
            )
            {
                return new HttpResponseMessage(HttpStatusCode.OK)
                {
                    Content = new StringContent(
                        $$"""{"user":{"id":"{{DiscordEventData.UserId}}","username":"Test user","discriminator":"1234"},"roles":[],"joined_at":"2020-01-01T00:00:00.000000+00:00","deaf":false,"mute":false}"""
                    ),
                };
            }

            if (
                (request.Method == HttpMethod.Put || request.Method == HttpMethod.Delete)
                && path.Contains("/members/", StringComparison.Ordinal)
                && path.Contains("/roles/", StringComparison.Ordinal)
            )
            {
                Requests.Add($"{request.Method} {path}");
                return new HttpResponseMessage(RejectRoleChanges ? HttpStatusCode.Forbidden : HttpStatusCode.NoContent);
            }

            throw new InvalidOperationException(
                $"Unexpected Discord HTTP request: {request.Method} {path}"
            );
        }
        Requests.Add(
            request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken)
        );
        return new HttpResponseMessage(RejectRequests ? HttpStatusCode.BadRequest : HttpStatusCode.NoContent)
        {
            Content = new StringContent(
                RejectRequests ? """{"message":"Test rejection","code":50035}""" : string.Empty
            ),
        };
    }
}
