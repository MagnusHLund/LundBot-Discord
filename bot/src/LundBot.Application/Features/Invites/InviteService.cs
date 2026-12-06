using System.Collections.Concurrent;
using LundBot.Application.Common.Caching;
using LundBot.Application.Discord.Guilds;
using LundBot.Application.Discord.Invites;
using LundBot.Application.Discord.Users;
using LundBot.Application.Features.Leaderboards.Contracts;
using Microsoft.Extensions.DependencyInjection;

namespace LundBot.Application.Features.Invites
{
    public sealed class InviteService : IInviteService
    {
        private readonly IDiscordGuildService _discordGuildService;
        private readonly ICacheService _cacheService;
        private readonly IServiceProvider _serviceProvider;

        private static readonly ConcurrentDictionary<ulong, SemaphoreSlim> _guildInviteLocks = new();

        private readonly ILogger _logger = Log.ForContext<InviteService>();

        public InviteService(
            IDiscordGuildService discordGuildService,
            ICacheService cacheService,
            IServiceProvider serviceProvider
        )
        {
            _discordGuildService = discordGuildService;
            _cacheService = cacheService;
            _serviceProvider = serviceProvider;
        }

        public async Task<bool> RegisterUserJoinedWithInviteAsync(DiscordGuildDto guild, DiscordUserDto userJoined)
        {
            SemaphoreSlim guildLock = _guildInviteLocks.GetOrAdd(guild.GuildId, _ => new SemaphoreSlim(1, 1));

            await guildLock.WaitAsync();
            try
            {
                // Discord does not provide a direct way to know who invited a user, so we have to compare the invite uses before and after the user joined.
                var newInvites = await _discordGuildService.GetGuildInvitesAsync(guild.GuildId);

                List<DiscordInviteDto>? oldInvites = _cacheService.Get<List<DiscordInviteDto>>(
                    CacheKeys.GuildInvites(guild.GuildId)
                );

                _cacheService.Set(CacheKeys.GuildInvites(guild.GuildId), newInvites.ToList());

                if (oldInvites is null)
                {
                    _logger.Information(
                        "Could not determine which invite was used for user {UserName} ({UserId}) joining guild {GuildName} ({GuildId}) because no previous invite snapshot exists.",
                        userJoined.Username,
                        userJoined.UserId,
                        guild.GuildName,
                        guild.GuildId
                    );

                    return false;
                }

                Dictionary<string, int> oldInviteUses = oldInvites.ToDictionary(
                    oldInvite => oldInvite.InviteCode,
                    oldInvite => oldInvite.Uses,
                    StringComparer.Ordinal
                );

                DiscordInviteDto? usedInvite = newInvites.FirstOrDefault(newInvite =>
                    newInvite.Uses > oldInviteUses.GetValueOrDefault(newInvite.InviteCode)
                );

                if (usedInvite is null)
                {
                    int newlyObservedInviteCount = newInvites.Count(newInvite =>
                        !oldInviteUses.ContainsKey(newInvite.InviteCode)
                    );
                    int invitesWithUsesCount = newInvites.Count(newInvite => newInvite.Uses > 0);

                    _logger.Information(
                        "Could not find an invite use increase for user {UserName} ({UserId}) joining guild {GuildName} ({GuildId}); cached {CachedInviteCount} invites, fetched {FetchedInviteCount}, {NewlyObservedInviteCount} newly observed, and {InvitesWithUsesCount} with uses.",
                        userJoined.Username,
                        userJoined.UserId,
                        guild.GuildName,
                        guild.GuildId,
                        oldInvites.Count,
                        newInvites.Count,
                        newlyObservedInviteCount,
                        invitesWithUsesCount
                    );

                    return false;
                }
                if (usedInvite.Inviter is null)
                {
                    _logger.Information(
                        "User {UserName} ({UserId}) joined guild {GuildName} ({GuildId}) using invite code {InviteCode} but the inviter is unknown.",
                        userJoined.Username,
                        userJoined.UserId,
                        guild.GuildName,
                        guild.GuildId,
                        usedInvite.InviteCode
                    );

                    return false;
                }

                DiscordUserDto inviter = usedInvite.Inviter;

                using var scope = _serviceProvider.CreateScope();
                var leaderboardService = scope.ServiceProvider.GetRequiredService<IInviteLeaderboardService>();

                return await leaderboardService.RegisterSuccessfullyInvitedUserAsync(guild, userJoined, inviter);
            }
            finally
            {
                guildLock.Release();
            }
        }
    }
}
