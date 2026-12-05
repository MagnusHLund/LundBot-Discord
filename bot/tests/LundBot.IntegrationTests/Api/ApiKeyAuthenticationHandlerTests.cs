using System.Text.Encodings.Web;
using LundBot.Presentation.Api.Authentication;
using LundBot.Presentation.Config;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;

namespace LundBot.IntegrationTests.Api;

public sealed class ApiKeyAuthenticationHandlerTests
{
    [Theory]
    [InlineData("", "")]
    [InlineData("configured-key", "")]
    public async Task Authenticate_fails_when_configured_or_supplied_key_is_blank(
        string configuredApiKey,
        string suppliedApiKey
    )
    {
        IOptionsMonitor<AuthenticationSchemeOptions> options = Substitute.For<
            IOptionsMonitor<AuthenticationSchemeOptions>
        >();
        options.Get("ApiKey").Returns(new AuthenticationSchemeOptions());

        ApiKeyAuthenticationHandler handler = new ApiKeyAuthenticationHandler(
            options,
            NullLoggerFactory.Instance,
            UrlEncoder.Default,
            Options.Create(new ServerConfig { ApiKey = configuredApiKey })
        );
        DefaultHttpContext context = new DefaultHttpContext();
        context.Request.Headers.Authorization = $"Bearer {suppliedApiKey}";
        await handler.InitializeAsync(
            new AuthenticationScheme("ApiKey", "ApiKey", typeof(ApiKeyAuthenticationHandler)),
            context
        );

        AuthenticateResult result = await handler.AuthenticateAsync();

        Assert.False(result.Succeeded);
        Assert.NotNull(result.Failure);
    }
}
