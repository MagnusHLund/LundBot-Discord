using System.Globalization;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Web;
using LundBot.Application.Features.Creators;
using LundBot.Application.Features.Creators.Dtos;
using LundBot.Domain.Creators;
using Microsoft.Extensions.Options;

namespace LundBot.Infrastructure.Creators
{
    public sealed class CreatorStreamingPlatformService : ICreatorStreamingPlatformService
    {
        private readonly HttpClient _httpClient;
        private readonly CreatorIntegrationsOptions _config;
        private readonly ILogger _logger = Log.ForContext<CreatorStreamingPlatformService>();
        private static readonly SemaphoreSlim _twitchTokenLock = new(1, 1);
        private static readonly SemaphoreSlim _kickTokenLock = new(1, 1);
        private static string? _twitchToken;
        private static string? _twitchClientId;
        private static DateTime _twitchTokenExpiresAtUtc;
        private static string? _kickToken;
        private static string? _kickClientId;
        private static DateTime _kickTokenExpiresAtUtc;

        public CreatorStreamingPlatformService(HttpClient httpClient, IOptions<CreatorIntegrationsOptions> config)
        {
            _httpClient = httpClient;
            _config = config.Value;
        }

        public bool IsConfiguredForAccountResolution(CreatorPlatformEnum platform) =>
            platform switch
            {
                CreatorPlatformEnum.Twitch => HasTwitchCredentials,
                CreatorPlatformEnum.YouTube => !string.IsNullOrWhiteSpace(_config.YouTube.ApiKey),
                CreatorPlatformEnum.Kick => HasKickCredentials,
                _ => false,
            };

        public Task<CreatorProviderAccountDto?> ResolveAccountAsync(CreatorPlatformEnum platform, string input) =>
            platform switch
            {
                CreatorPlatformEnum.Twitch => ResolveTwitchAccountAsync(input),
                CreatorPlatformEnum.YouTube => ResolveYouTubeAccountAsync(input),
                CreatorPlatformEnum.Kick => ResolveKickAccountAsync(input),
                _ => Task.FromResult<CreatorProviderAccountDto?>(null),
            };

        public async Task<CreatorPublishedContentResolutionDto> ResolvePublishedContentAsync(string url)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out Uri? uri) || uri.Scheme is not ("http" or "https"))
            {
                return CreatorPublishedContentResolutionDto.Invalid();
            }

            string host = uri.Host.ToLowerInvariant();
            if (host is "twitch.tv" or "www.twitch.tv" or "m.twitch.tv" or "clips.twitch.tv")
            {
                string[] segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
                string? broadcasterId = null;
                bool hasParsableLocator = false;
                if (host == "clips.twitch.tv" || (segments.Length > 0 && segments[0].Equals("clip", StringComparison.OrdinalIgnoreCase)))
                {
                    string? clipId = segments.LastOrDefault();
                    hasParsableLocator = !string.IsNullOrWhiteSpace(clipId);
                    broadcasterId = clipId is null ? null : await GetTwitchContentOwnerIdAsync("clips", clipId, "broadcaster_id");
                }
                else if (segments.Length > 1 && segments[0].Equals("videos", StringComparison.OrdinalIgnoreCase))
                {
                    hasParsableLocator = true;
                    broadcasterId = await GetTwitchContentOwnerIdAsync("videos", segments[1], "user_id");
                }
                else if (segments.Length > 2 && segments[1].Equals("clip", StringComparison.OrdinalIgnoreCase))
                {
                    hasParsableLocator = true;
                    broadcasterId = await GetTwitchContentOwnerIdAsync("clips", segments[2], "broadcaster_id");
                }
                else if (TryGetTwitchLogin(uri) is string resolvedLogin)
                {
                    hasParsableLocator = true;
                    broadcasterId = (await ResolveTwitchAccountAsync(resolvedLogin))?.ProviderAccountId;
                }

                if (!hasParsableLocator)
                {
                    return CreatorPublishedContentResolutionDto.Invalid();
                }

                string? description = broadcasterId is null
                    ? null
                    : await GetTwitchDescriptionAsync(broadcasterId);
                return broadcasterId is null || description is null
                    ? CreatorPublishedContentResolutionDto.Unavailable()
                    : CreatorPublishedContentResolutionDto.Resolved(
                        new CreatorPublishedContentDto(CreatorPlatformEnum.Twitch, broadcasterId, description)
                    );
            }

            if (host is "youtube.com" or "www.youtube.com" or "m.youtube.com" or "youtu.be" or "www.youtu.be")
            {
                string? videoId = TryGetYouTubeVideoId(uri);
                if (videoId is null)
                {
                    return CreatorPublishedContentResolutionDto.Invalid();
                }
                return await GetYouTubeVideoAsync(videoId);
            }

            if (host is "kick.com" or "www.kick.com")
            {
                string? slug = TryGetKickSlug(uri.AbsoluteUri);
                if (slug is null)
                {
                    _logger.Warning("Could not parse a Kick slug from advertisement URL {Url}.", url);
                    return CreatorPublishedContentResolutionDto.Invalid();
                }
                JsonElement? channel = await GetKickChannelAsync(slug);
                string publicPageText = await GetKickPublicPageTextAsync(slug);
                string? publicProfileDescription =
                    TryGetKickProfileDescription(publicPageText, slug);
                if (channel is null)
                {
                    if (publicProfileDescription is null)
                    {
                        _logger.Warning(
                            "Kick API and public profile metadata could not resolve a description for Kick channel {Slug}.",
                            slug
                        );
                        return CreatorPublishedContentResolutionDto.Unavailable();
                    }
                    _logger.Information(
                        "Resolved Kick channel {Slug} from public profile metadata.",
                        slug
                    );
                    return CreatorPublishedContentResolutionDto.Incomplete(
                        new CreatorPublishedContentDto(
                            CreatorPlatformEnum.Kick,
                            slug,
                            publicProfileDescription
                        )
                    );
                }
                string broadcasterId = channel.Value.GetProperty("broadcaster_user_id").GetInt64().ToString(CultureInfo.InvariantCulture);
                string description = channel.Value.TryGetProperty("channel_description", out JsonElement channelDescription)
                    ? channelDescription.GetString() ?? string.Empty
                    : string.Empty;
                if (!string.IsNullOrWhiteSpace(publicProfileDescription))
                {
                    description = string.Join(
                        Environment.NewLine,
                        description,
                        publicProfileDescription
                    );
                }
                if (channel.Value.TryGetProperty("stream_title", out JsonElement streamTitle))
                {
                    string title = streamTitle.GetString() ?? string.Empty;
                    description = string.Join(
                        Environment.NewLine,
                        new[] { description, title }.Where(value => !string.IsNullOrWhiteSpace(value))
                    );
                }
                return string.IsNullOrWhiteSpace(broadcasterId)
                    ? CreatorPublishedContentResolutionDto.Invalid()
                    : CreatorPublishedContentResolutionDto.Resolved(
                        new CreatorPublishedContentDto(CreatorPlatformEnum.Kick, broadcasterId, description)
                    );
            }

            return CreatorPublishedContentResolutionDto.Invalid();
        }

        private bool HasTwitchCredentials =>
            !string.IsNullOrWhiteSpace(_config.Twitch.ClientId)
            && !string.IsNullOrWhiteSpace(_config.Twitch.ClientSecret);

        private bool HasKickCredentials =>
            !string.IsNullOrWhiteSpace(_config.Kick.ClientId)
            && !string.IsNullOrWhiteSpace(_config.Kick.ClientSecret);

        private async Task<string?> GetTwitchDescriptionAsync(string providerAccountId)
        {
            string? token = await GetTwitchAccessTokenAsync();
            if (token is null)
            {
                return null;
            }

            using HttpRequestMessage request = CreateTwitchRequest(
                HttpMethod.Get,
                $"https://api.twitch.tv/helix/users?id={Uri.EscapeDataString(providerAccountId)}",
                token
            );
            string description = string.Empty;
            try
            {
                using HttpResponseMessage response = await _httpClient.SendAsync(request);
                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }

                using JsonDocument document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
                JsonElement user = document.RootElement.GetProperty("data").EnumerateArray().FirstOrDefault();
                if (user.ValueKind != JsonValueKind.Object)
                {
                    return null;
                }
                description = user.GetProperty("description").GetString() ?? string.Empty;
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Could not read Twitch description for account {ProviderAccountId}.", providerAccountId);
                return null;
            }

            return description;
        }

        private async Task<string> GetKickPublicPageTextAsync(string slug)
        {
            try
            {
                return await _httpClient.GetStringAsync($"https://kick.com/{Uri.EscapeDataString(slug)}");
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Could not read the public Kick page for account {Slug}.", slug);
                return string.Empty;
            }
        }

        private static string? TryGetKickProfileDescription(string html, string slug)
        {
            if (string.IsNullOrWhiteSpace(html))
            {
                return null;
            }

            List<string> descriptions = new();
            string? discordCode = TryGetKickDiscordSocialCode(html);
            if (!string.IsNullOrWhiteSpace(discordCode))
            {
                descriptions.Add($"https://discord.gg/{discordCode}");
            }

            MatchCollection jsonLdScripts = Regex.Matches(
                html,
                @"<script[^>]*type=[""']application/ld\+json[""'][^>]*>(.*?)</script>",
                RegexOptions.IgnoreCase | RegexOptions.Singleline
            );
            foreach (Match script in jsonLdScripts)
            {
                try
                {
                    using JsonDocument document = JsonDocument.Parse(script.Groups[1].Value);
                    CollectJsonDescriptions(document.RootElement, descriptions);
                }
                catch (JsonException)
                {
                    continue;
                }
            }

            return descriptions.Count == 0
                ? null
                : string.Join(Environment.NewLine, descriptions.Distinct(StringComparer.Ordinal));
        }

        private static string? TryGetKickDiscordSocialCode(string html)
        {
            MatchCollection scripts = Regex.Matches(
                html,
                @"<script[^>]*>(.*?)</script>",
                RegexOptions.IgnoreCase | RegexOptions.Singleline
            );
            foreach (Match script in scripts)
            {
                string scriptText = script.Groups[1].Value;
                foreach (Match assignment in Regex.Matches(
                    scriptText,
                    @"(?:window\.__states|__states)\s*=\s*",
                    RegexOptions.IgnoreCase
                ))
                {
                    int start = assignment.Index + assignment.Length;
                    while (start < scriptText.Length && char.IsWhiteSpace(scriptText[start]))
                    {
                        start++;
                    }
                    if (start >= scriptText.Length)
                    {
                        continue;
                    }
                    if (!TryExtractBalancedJson(scriptText, start, out string json))
                    {
                        continue;
                    }
                    if (TryFindDiscordProperty(json, out string? discordCode))
                    {
                        return discordCode;
                    }
                    string htmlDecodedJson = HttpUtility.HtmlDecode(json);
                    if (TryFindDiscordProperty(htmlDecodedJson, out discordCode))
                    {
                        return discordCode;
                    }
                }
            }
            return null;
        }

        private static bool TryExtractBalancedJson(string text, int start, out string json)
        {
            json = string.Empty;
            char opening = text[start];
            if (opening is not ('{' or '['))
            {
                return false;
            }
            char closing = opening == '{' ? '}' : ']';
            int depth = 0;
            bool inString = false;
            bool escaped = false;
            for (int index = start; index < text.Length; index++)
            {
                char character = text[index];
                if (inString)
                {
                    if (escaped)
                    {
                        escaped = false;
                    }
                    else if (character == '\\')
                    {
                        escaped = true;
                    }
                    else if (character == '"')
                    {
                        inString = false;
                    }
                    continue;
                }
                if (character == '"')
                {
                    inString = true;
                }
                else if (character == opening)
                {
                    depth++;
                }
                else if (character == closing)
                {
                    depth--;
                    if (depth == 0)
                    {
                        json = text[start..(index + 1)];
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool TryFindDiscordProperty(string json, out string? discordCode)
        {
            discordCode = null;
            try
            {
                using JsonDocument document = JsonDocument.Parse(json);
                FindDiscordProperty(document.RootElement, ref discordCode);
                if (string.IsNullOrWhiteSpace(discordCode))
                {
                    return false;
                }
                discordCode = discordCode.Trim().TrimEnd('/');
                return Uri.TryCreate(discordCode, UriKind.Absolute, out Uri? discordUri)
                    ? TryNormalizeDiscordInvite(discordUri, out discordCode)
                    : IsValidInviteCode(discordCode);
            }
            catch (JsonException)
            {
                return false;
            }
        }

        private static void FindDiscordProperty(JsonElement element, ref string? discordCode)
        {
            if (!string.IsNullOrWhiteSpace(discordCode))
            {
                return;
            }
            switch (element.ValueKind)
            {
                case JsonValueKind.Object:
                    foreach (JsonProperty property in element.EnumerateObject())
                    {
                        if (
                            property.NameEquals("discord")
                            && property.Value.ValueKind == JsonValueKind.String
                        )
                        {
                            discordCode = property.Value.GetString();
                            return;
                        }
                        FindDiscordProperty(property.Value, ref discordCode);
                    }
                    break;
                case JsonValueKind.Array:
                    foreach (JsonElement item in element.EnumerateArray())
                    {
                        FindDiscordProperty(item, ref discordCode);
                    }
                    break;
            }
        }

        private static bool TryNormalizeDiscordInvite(Uri uri, out string? code)
        {
            code = null;
            string host = uri.Host.ToLowerInvariant();
            if (host is "discord.gg" or "www.discord.gg")
            {
                code = uri.AbsolutePath.Trim('/');
            }
            else if (
                host is "discord.com" or "www.discord.com" or "discordapp.com" or "www.discordapp.com"
                && uri.AbsolutePath.Trim('/').StartsWith("invite/", StringComparison.OrdinalIgnoreCase)
            )
            {
                code = uri.AbsolutePath.Trim('/')[("invite/".Length)..];
            }
            return IsValidInviteCode(code);
        }

        private static bool IsValidInviteCode(string? code) =>
            code is not null
            && code.Length is > 0 and <= 64
            && code.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_');

        private static void CollectJsonDescriptions(JsonElement element, ICollection<string> descriptions)
        {
            switch (element.ValueKind)
            {
                case JsonValueKind.Object:
                    foreach (JsonProperty property in element.EnumerateObject())
                    {
                        if (
                            property.NameEquals("description")
                            && property.Value.ValueKind == JsonValueKind.String
                        )
                        {
                            string? description = property.Value.GetString();
                            if (!string.IsNullOrWhiteSpace(description))
                            {
                                descriptions.Add(HttpUtility.HtmlDecode(description));
                            }
                        }
                        CollectJsonDescriptions(property.Value, descriptions);
                    }
                    break;
                case JsonValueKind.Array:
                    foreach (JsonElement item in element.EnumerateArray())
                    {
                        CollectJsonDescriptions(item, descriptions);
                    }
                    break;
            }
        }

        private async Task<string?> GetTwitchContentOwnerIdAsync(string endpoint, string contentId, string ownerField)
        {
            string? token = await GetTwitchAccessTokenAsync();
            if (token is null)
            {
                return null;
            }
            using HttpRequestMessage request = CreateTwitchRequest(
                HttpMethod.Get,
                $"https://api.twitch.tv/helix/{endpoint}?id={Uri.EscapeDataString(contentId)}",
                token
            );
            try
            {
                using HttpResponseMessage response = await _httpClient.SendAsync(request);
                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }
                using JsonDocument document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
                JsonElement content = document.RootElement.GetProperty("data").EnumerateArray().FirstOrDefault();
                return content.ValueKind == JsonValueKind.Object && content.TryGetProperty(ownerField, out JsonElement owner)
                    ? owner.GetString()
                    : null;
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Could not resolve Twitch {Endpoint} content {ContentId}.", endpoint, contentId);
                return null;
            }
        }

        private async Task<CreatorPublishedContentResolutionDto> GetYouTubeVideoAsync(string videoId)
        {
            if (string.IsNullOrWhiteSpace(_config.YouTube.ApiKey))
            {
                return CreatorPublishedContentResolutionDto.Unavailable();
            }

            string url =
                "https://www.googleapis.com/youtube/v3/videos?part=snippet&id="
                + Uri.EscapeDataString(videoId)
                + "&key="
                + Uri.EscapeDataString(_config.YouTube.ApiKey);
            try
            {
                using HttpResponseMessage response = await _httpClient.GetAsync(url);
                if (response.StatusCode is System.Net.HttpStatusCode.NotFound
                    or System.Net.HttpStatusCode.BadRequest)
                {
                    return CreatorPublishedContentResolutionDto.Invalid();
                }
                if (!response.IsSuccessStatusCode)
                {
                    return CreatorPublishedContentResolutionDto.Unavailable();
                }
                using JsonDocument document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
                JsonElement videos = document.RootElement.GetProperty("items");
                JsonElement video = videos.EnumerateArray().FirstOrDefault();
                if (video.ValueKind != JsonValueKind.Object)
                {
                    return CreatorPublishedContentResolutionDto.Invalid();
                }

                JsonElement snippet = video.GetProperty("snippet");
                string channelId = snippet.GetProperty("channelId").GetString() ?? string.Empty;
                string description = snippet.TryGetProperty("description", out JsonElement descriptionElement)
                    ? descriptionElement.GetString() ?? string.Empty
                    : string.Empty;
                return CreatorPublishedContentResolutionDto.Resolved(
                    new CreatorPublishedContentDto(CreatorPlatformEnum.YouTube, channelId, description)
                );
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Could not read YouTube video {VideoId}.", videoId);
                return CreatorPublishedContentResolutionDto.Unavailable();
            }
        }

        private async Task<CreatorProviderAccountDto?> ResolveTwitchAccountAsync(string input)
        {
            string? login = input.Trim().TrimStart('@');
            if (Uri.TryCreate(input.Trim(), UriKind.Absolute, out Uri? uri))
            {
                if (uri.Host is not ("twitch.tv" or "www.twitch.tv"))
                {
                    return null;
                }
                login = TryGetTwitchLogin(uri);
            }
            if (login is null || !IsValidTwitchLogin(login))
            {
                return null;
            }

            string? token = await GetTwitchAccessTokenAsync();
            if (token is null)
            {
                return null;
            }

            using HttpRequestMessage request = CreateTwitchRequest(
                HttpMethod.Get,
                $"https://api.twitch.tv/helix/users?login={Uri.EscapeDataString(login)}",
                token
            );
            try
            {
                using HttpResponseMessage response = await _httpClient.SendAsync(request);
                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }
                using JsonDocument document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
                JsonElement user = document.RootElement.GetProperty("data").EnumerateArray().FirstOrDefault();
                if (user.ValueKind != JsonValueKind.Object)
                {
                    return null;
                }
                string id = user.GetProperty("id").GetString() ?? string.Empty;
                string resolvedLogin = user.GetProperty("login").GetString() ?? login;
                string displayName = user.GetProperty("display_name").GetString() ?? resolvedLogin;
                return new CreatorProviderAccountDto(CreatorPlatformEnum.Twitch, id, displayName, $"https://www.twitch.tv/{resolvedLogin}");
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Could not resolve Twitch account {Login}.", login);
                return null;
            }
        }

        private async Task<CreatorProviderAccountDto?> ResolveYouTubeAccountAsync(string input)
        {
            if (string.IsNullOrWhiteSpace(_config.YouTube.ApiKey) || !TryParseYouTubeChannelIdentifier(input, out string parameter, out string identifier))
            {
                return null;
            }

            string url =
                $"https://www.googleapis.com/youtube/v3/channels?part=snippet&{parameter}="
                + Uri.EscapeDataString(identifier)
                + "&key="
                + Uri.EscapeDataString(_config.YouTube.ApiKey);
            try
            {
                using JsonDocument document = await JsonDocument.ParseAsync(await _httpClient.GetStreamAsync(url));
                JsonElement channels = document.RootElement.GetProperty("items");
                JsonElement channel = channels.EnumerateArray().FirstOrDefault();
                if (channel.ValueKind != JsonValueKind.Object)
                {
                    return null;
                }
                string id = channel.GetProperty("id").GetString() ?? string.Empty;
                string name = channel.GetProperty("snippet").GetProperty("title").GetString() ?? id;
                return new CreatorProviderAccountDto(CreatorPlatformEnum.YouTube, id, name, $"https://www.youtube.com/channel/{Uri.EscapeDataString(id)}");
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Could not resolve YouTube channel {Identifier}.", identifier);
                return null;
            }
        }

        private async Task<CreatorProviderAccountDto?> ResolveKickAccountAsync(string input)
        {
            string? slug = TryGetKickSlug(input);
            if (slug is null)
            {
                slug = input.Trim().TrimStart('@');
            }
            if (!IsValidKickSlug(slug) || await GetKickChannelAsync(slug) is not JsonElement channel)
            {
                return null;
            }

            string id = channel.GetProperty("broadcaster_user_id").GetInt64().ToString(CultureInfo.InvariantCulture);
            string resolvedSlug = channel.GetProperty("slug").GetString() ?? slug;
            return new CreatorProviderAccountDto(CreatorPlatformEnum.Kick, id, resolvedSlug, $"https://kick.com/{resolvedSlug}");
        }

        private async Task<JsonElement?> GetKickChannelAsync(string slug)
        {
            string? token = await GetKickAccessTokenAsync();
            if (token is null)
            {
                return null;
            }
            using HttpRequestMessage request = new(
                HttpMethod.Get,
                $"https://api.kick.com/public/v1/channels?slug={Uri.EscapeDataString(slug)}"
            );
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
            try
            {
                using HttpResponseMessage response = await _httpClient.SendAsync(request);
                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }
                using JsonDocument document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
                JsonElement channels = document.RootElement.GetProperty("data");
                JsonElement channel = channels.EnumerateArray().FirstOrDefault();
                return channel.ValueKind == JsonValueKind.Object ? channel.Clone() : null;
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Could not read Kick channel {Slug}.", slug);
                return null;
            }
        }

        private async Task<string?> GetTwitchAccessTokenAsync()
        {
            if (!HasTwitchCredentials)
            {
                return null;
            }
            if (_twitchToken is not null && _twitchClientId == _config.Twitch.ClientId && _twitchTokenExpiresAtUtc > DateTime.UtcNow.AddMinutes(2))
            {
                return _twitchToken;
            }
            await _twitchTokenLock.WaitAsync();
            try
            {
                Dictionary<string, string> values = new()
                {
                    ["client_id"] = _config.Twitch.ClientId,
                    ["client_secret"] = _config.Twitch.ClientSecret,
                    ["grant_type"] = "client_credentials",
                };
                using HttpResponseMessage response = await _httpClient.PostAsync("https://id.twitch.tv/oauth2/token", new FormUrlEncodedContent(values));
                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }
                using JsonDocument document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
                _twitchToken = document.RootElement.GetProperty("access_token").GetString();
                _twitchClientId = _config.Twitch.ClientId;
                _twitchTokenExpiresAtUtc = DateTime.UtcNow.AddSeconds(document.RootElement.GetProperty("expires_in").GetInt32());
                return _twitchToken;
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Could not obtain a Twitch access token.");
                return null;
            }
            finally
            {
                _twitchTokenLock.Release();
            }
        }

        private async Task<string?> GetKickAccessTokenAsync()
        {
            if (!HasKickCredentials)
            {
                return null;
            }
            if (_kickToken is not null && _kickClientId == _config.Kick.ClientId && _kickTokenExpiresAtUtc > DateTime.UtcNow.AddMinutes(2))
            {
                return _kickToken;
            }
            await _kickTokenLock.WaitAsync();
            try
            {
                Dictionary<string, string> values = new()
                {
                    ["client_id"] = _config.Kick.ClientId,
                    ["client_secret"] = _config.Kick.ClientSecret,
                    ["grant_type"] = "client_credentials",
                };
                using HttpResponseMessage response = await _httpClient.PostAsync("https://id.kick.com/oauth/token", new FormUrlEncodedContent(values));
                if (!response.IsSuccessStatusCode)
                {
                    return null;
                }
                using JsonDocument document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
                _kickToken = document.RootElement.GetProperty("access_token").GetString();
                _kickClientId = _config.Kick.ClientId;
                _kickTokenExpiresAtUtc = DateTime.UtcNow.AddSeconds(document.RootElement.GetProperty("expires_in").GetInt32());
                return _kickToken;
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Could not obtain a Kick access token.");
                return null;
            }
            finally
            {
                _kickTokenLock.Release();
            }
        }

        private HttpRequestMessage CreateTwitchRequest(HttpMethod method, string url, string accessToken)
        {
            HttpRequestMessage request = new(method, url);
            request.Headers.Add("Client-Id", _config.Twitch.ClientId);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            return request;
        }

        private static string? TryGetTwitchLogin(Uri uri)
        {
            if (uri.Host is not ("twitch.tv" or "www.twitch.tv" or "m.twitch.tv"))
            {
                return null;
            }
            string login = uri.AbsolutePath.Trim('/').Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? string.Empty;
            if (login.Equals("videos", StringComparison.OrdinalIgnoreCase) || login.Equals("clip", StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }
            return IsValidTwitchLogin(login) ? login : null;
        }

        private static bool IsValidTwitchLogin(string login) =>
            login.Length is > 0 and <= 25 && login.All(character => char.IsAsciiLetterOrDigit(character) || character == '_');

        private static bool TryParseYouTubeChannelIdentifier(string input, out string parameter, out string identifier)
        {
            parameter = "forHandle";
            identifier = input.Trim();
            if (Uri.TryCreate(identifier, UriKind.Absolute, out Uri? uri))
            {
                if (uri.Host is not ("youtube.com" or "www.youtube.com" or "m.youtube.com"))
                {
                    return false;
                }
                string[] segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
                if (segments.Length >= 2 && segments[0].Equals("channel", StringComparison.OrdinalIgnoreCase))
                {
                    parameter = "id";
                    identifier = segments[1];
                    return true;
                }
                if (segments.Length >= 2 && segments[0].Equals("user", StringComparison.OrdinalIgnoreCase))
                {
                    parameter = "forUsername";
                    identifier = segments[1];
                    return true;
                }
                if (segments.Length > 0 && segments[0].StartsWith('@'))
                {
                    identifier = Uri.UnescapeDataString(segments[0]);
                    return true;
                }
                return false;
            }
            if (identifier.StartsWith("UC", StringComparison.Ordinal) && identifier.Length >= 20)
            {
                parameter = "id";
                return true;
            }
            if (identifier.StartsWith('@'))
            {
                return identifier.Length > 1;
            }
            if (identifier.Length is > 0 and <= 100 && !identifier.Contains('/') && !identifier.Contains('?'))
            {
                identifier = "@" + identifier;
                return true;
            }
            return false;
        }

        private static string? TryGetYouTubeVideoId(Uri uri)
        {
            if (uri.Host is "youtu.be" or "www.youtu.be")
            {
                return uri.AbsolutePath.Trim('/').Split('/').FirstOrDefault();
            }
            string[] segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
            if (segments.Length > 1 && segments[0] is "live" or "shorts" or "embed")
            {
                return segments[1];
            }
            return uri.Host is "youtube.com" or "www.youtube.com" or "m.youtube.com"
                ? System.Web.HttpUtility.ParseQueryString(uri.Query)["v"]
                : null;
        }

        private static string? TryGetKickSlug(string input)
        {
            if (Uri.TryCreate(input.Trim(), UriKind.Absolute, out Uri? uri))
            {
                if (uri.Host is not ("kick.com" or "www.kick.com"))
                {
                    return null;
                }
                string[] segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
                return segments.Length > 0 && IsValidKickSlug(segments[0]) ? segments[0] : null;
            }
            string slug = input.Trim().TrimStart('@');
            return IsValidKickSlug(slug) ? slug : null;
        }

        private static bool IsValidKickSlug(string slug) =>
            slug.Length is > 0 and <= 25 && slug.All(character => char.IsAsciiLetterOrDigit(character) || character is '_' or '-');
    }
}
