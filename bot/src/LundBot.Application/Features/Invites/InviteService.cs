using System.Collections.Concurrent;
using LundBot.Application.Common.Caching;
using LundBot.Application.Discord.Guilds;
using LundBot.Application.Discord.Invites;
using LundBot.Application.Discord.Users;
using LundBot.Application.Features.Creators;
using LundBot.Application.Features.Leaderboards.Contracts;
using LundBot.Application.Common.Exceptions;
using Microsoft.Extensions.DependencyInjection;
using LundBot.Domain.Creators;

namespace LundBot.Application.Features.Invites
{
    public sealed class InviteService : IInviteService
    {
        private readonly IDiscordGuildService _discordGuildService;
        private readonly ICacheService _cacheService;
        private readonly IServiceProvider _serviceProvider;
        private readonly ICreatorRepository _creatorRepository;

        private static readonly ConcurrentDictionary<ulong, SemaphoreSlim> _guildInviteLocks = new();
        private static readonly ConcurrentDictionary<
            (ulong GuildId, ulong UserId),
            PendingInviteJoin
        > _pendingInviteJoins = new();

        private readonly ILogger _logger = Log.ForContext<InviteService>();

        public InviteService(
            IDiscordGuildService discordGuildService,
            ICacheService cacheService,
            IServiceProvider serviceProvider,
            ICreatorRepository creatorRepository
        )
        {
            _discordGuildService = discordGuildService;
            _cacheService = cacheService;
            _serviceProvider = serviceProvider;
            _creatorRepository = creatorRepository;
        }

        public async Task<bool> RegisterUserJoinedWithInviteAsync(DiscordGuildDto guild, DiscordUserDto userJoined)
        {
            SemaphoreSlim guildLock = _guildInviteLocks.GetOrAdd(guild.GuildId, _ => new SemaphoreSlim(1, 1));

            await guildLock.WaitAsync();
            try
            {
                await RetryPendingInviteJoinsAsync(guild);
                // Discord does not provide a direct way to know who invited a user, so we have to compare the invite uses before and after the user joined.
                var newInvites = await _discordGuildService.GetGuildInvitesAsync(guild.GuildId);

                List<DiscordInviteDto>? oldInvites = _cacheService.Get<List<DiscordInviteDto>>(
                    CacheKeys.GuildInvites(guild.GuildId)
                );

                if (oldInvites is null)
                {
                    _cacheService.Set(CacheKeys.GuildInvites(guild.GuildId), newInvites.ToList());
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
                    _cacheService.Set(CacheKeys.GuildInvites(guild.GuildId), newInvites.ToList());
                    int newlyObservedInviteCount = newInvites.Count(newInvite =>
                        !oldInviteUses.ContainsKey(newInvite.InviteCode)
                    );
                    int invitesWithUsesCount = newInvites.Count(newInvite => newInvite.Uses > 0);

                    _logger.Debug(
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

                _cacheService.Set(
                    CacheKeys.GuildInvites(guild.GuildId),
                    newInvites.ToList()
                );
                CreatorProfile? creatorProfile;
                try
                {
                    creatorProfile = await _creatorRepository.GetProfileByInviteCodeAsync(
                        guild.GuildId,
                        usedInvite.InviteCode
                    );
                }
                catch (RepositoryException ex)
                {
                    _logger.Warning(
                        ex,
                        "Could not resolve creator attribution for invite {InviteCode} used by Discord user {UserId}; retaining the join for retry.",
                        usedInvite.InviteCode,
                        userJoined.UserId
                    );
                    _cacheService.Set(
                        CacheKeys.GuildInvites(guild.GuildId),
                        newInvites.ToList()
                    );
                    _pendingInviteJoins[(guild.GuildId, userJoined.UserId)] = new PendingInviteJoin(
                        guild,
                        userJoined,
                        usedInvite,
                        newInvites.ToList()
                    );
                    return false;
                }

                DiscordUserDto? inviter;
                if (creatorProfile is not null)
                {
                    inviter = new DiscordUserDto(creatorProfile.DiscordUserId, "Creator", null);
                }
                else
                {
                    inviter = usedInvite.Inviter;
                }

                if (inviter is null)
                {
                    _logger.Debug(
                        "User {UserName} ({UserId}) joined guild {GuildName} ({GuildId}) using invite code {InviteCode} but the inviter is unknown.",
                        userJoined.Username,
                        userJoined.UserId,
                        guild.GuildName,
                        guild.GuildId,
                        usedInvite.InviteCode
                    );

                    _cacheService.Set(CacheKeys.GuildInvites(guild.GuildId), newInvites.ToList());
                    return false;
                }

                using var scope = _serviceProvider.CreateScope();
                var leaderboardService = scope.ServiceProvider.GetRequiredService<IInviteLeaderboardService>();

                try
                {
                    bool registered = await leaderboardService.RegisterSuccessfullyInvitedUserAsync(
                        guild,
                        userJoined,
                        inviter
                    );
                    return registered;
                }
                catch (LundBot.Application.Common.Exceptions.CommandException ex)
                {
                    _logger.Warning(
                        ex,
                        "Could not record invite attribution for Discord user {UserId}; retaining the join for retry.",
                        userJoined.UserId
                    );
                    _pendingInviteJoins[(guild.GuildId, userJoined.UserId)] = new PendingInviteJoin(
                        guild,
                        userJoined,
                        usedInvite,
                        newInvites.ToList()
                    );
                    return false;
                }
                catch (InvalidOperationException ex)
                {
                    _logger.Warning(
                        ex,
                        "Could not verify invite attribution for Discord user {UserId}; retaining the join for retry.",
                        userJoined.UserId
                    );
                    _pendingInviteJoins[(guild.GuildId, userJoined.UserId)] = new PendingInviteJoin(
                        guild,
                        userJoined,
                        usedInvite,
                        newInvites.ToList()
                    );
                    return false;
                }
            }
            finally
            {
                guildLock.Release();
            }
        }

        private async Task RetryPendingInviteJoinsAsync(DiscordGuildDto guild)
        {
            foreach ((ulong GuildId, ulong UserId) key in _pendingInviteJoins.Keys)
            {
                if (key.GuildId != guild.GuildId
                    || !_pendingInviteJoins.TryGetValue(key, out PendingInviteJoin? pending))
                {
                    continue;
                }

                try
                {
                    CreatorProfile? creatorProfile =
                        await _creatorRepository.GetProfileByInviteCodeAsync(
                            guild.GuildId,
                            pending.UsedInvite.InviteCode
                        );
                    DiscordUserDto? inviter = creatorProfile is not null
                        ? new DiscordUserDto(creatorProfile.DiscordUserId, "Creator", null)
                        : pending.UsedInvite.Inviter;
                    if (inviter is null)
                    {
                        _pendingInviteJoins.TryRemove(key, out _);
                        continue;
                    }

                    using var scope = _serviceProvider.CreateScope();
                    IInviteLeaderboardService leaderboardService =
                        scope.ServiceProvider.GetRequiredService<IInviteLeaderboardService>();
                    bool registered = await leaderboardService.RegisterSuccessfullyInvitedUserAsync(
                        guild,
                        pending.UserJoined,
                        inviter
                    );
                    if (registered)
                    {
                        _pendingInviteJoins.TryRemove(key, out _);
                    }
                    else
                    {
                        _pendingInviteJoins.TryRemove(key, out _);
                    }
                }
                catch (RepositoryException)
                {
                    // Retain the pending join until creator attribution succeeds.
                }
                catch (Exception ex)
                {
                    _logger.Warning(
                        ex,
                        "Could not complete pending invite attribution for Discord user {UserId}; retaining it for retry.",
                        pending.UserJoined.UserId
                    );
                }
            }
        }

        private sealed record PendingInviteJoin(
            DiscordGuildDto Guild,
            DiscordUserDto UserJoined,
            DiscordInviteDto UsedInvite,
            List<DiscordInviteDto> NewInviteSnapshot
        );
    }
}
