using System.Security.Claims;
using System.Text.Encodings.Web;
using LundBot.Presentation.Config;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LundBot.Presentation.Api.Authentication
{
    public sealed class ApiKeyAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        private readonly ServerConfig _serverConfig;

        public ApiKeyAuthenticationHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            IOptions<ServerConfig> serverConfig
        )
            : base(options, logger, encoder)
        {
            _serverConfig = serverConfig.Value;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            const string prefix = "Bearer ";

            if (string.IsNullOrWhiteSpace(_serverConfig.ApiKey))
            {
                return await Task.FromResult(
                    AuthenticateResult.Fail("API key authentication is not configured.")
                );
            }

            if (!Request.Headers.TryGetValue("Authorization", out var authorization))
            {
                return await Task.FromResult(AuthenticateResult.NoResult());
            }

            string value = authorization.ToString();

            if (!value.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                return await Task.FromResult(AuthenticateResult.NoResult());
            }

            string apiKey = value[prefix.Length..].Trim();

            if (string.IsNullOrWhiteSpace(apiKey) || apiKey != _serverConfig.ApiKey)
            {
                return await Task.FromResult(AuthenticateResult.Fail("Invalid API key."));
            }

            ClaimsIdentity? identity = new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.Name, "ApiClient") },
                Scheme.Name
            );

            ClaimsPrincipal? principal = new ClaimsPrincipal(identity);

            return await Task.FromResult(
                AuthenticateResult.Success(new AuthenticationTicket(principal, Scheme.Name))
            );
        }
    }
}
