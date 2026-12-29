using LundBot.Application.Common.Persistence;
using LundBot.Application.Discord.Channels;
using LundBot.Application.Discord.Guilds;
using LundBot.Application.Discord.Roles;
using LundBot.Application.Discord.Users;
using LundBot.Application.Features.Leaderboards.Contracts;
using LundBot.Application.Features.Leaderboards.Shared;
using LundBot.Domain.Leaderboards;
using Microsoft.Extensions.Hosting;

namespace LundBot.Application.Features.Leaderboards.Types
{
    public sealed class InviteLeaderboardService : AbstractLeaderboardService, IInviteLeaderboardService
    {
        private readonly IHostEnvironment _hostEnvironment;
        private readonly IDiscordRoleService _discordRoleService;
        private readonly ILeaderboardRepository _leaderboardRepository;

        private readonly ILogger _logger = Log.ForContext<InviteLeaderboardService>();

        public InviteLeaderboardService(
            IHostEnvironment hostEnvironment,
            IDiscordRoleService discordRoleService,
            ILeaderboardRepository leaderboardRepository,
            ILeaderboardScoreSourceRepository leaderboardScoreSourceRepository,
            ILeaderboardScoreRepository leaderboardScoreRepository,
            IDiscordChannelService discordChannelService,
            ILeaderboardQueue leaderboardQueue,
            ILeaderboardService leaderboardService,
            IUnitOfWork unitOfWork
        )
            : base(
                discordChannelService,
                leaderboardQueue,
                leaderboardScoreRepository,
                leaderboardScoreSourceRepository,
                leaderboardService,
                unitOfWork
            )
        {
            _hostEnvironment = hostEnvironment;
            _discordRoleService = discordRoleService;
            _leaderboardRepository = leaderboardRepository;
        }

        public async Task<bool> RegisterSuccessfullyInvitedUserAsync(
            DiscordGuildDto guild,
            DiscordUserDto userJoined,
            DiscordUserDto userInvitedBy
        )
        {
            bool isOwner = _hostEnvironment.IsProduction()
                && await _discordRoleService.IsMemberOwnerAsync(userInvitedBy.UserId, guild.GuildId);
            DiscordMemberLookupDto memberLookup =
                await _discordRoleService.IsMemberABotAsync(userInvitedBy.UserId, guild.GuildId);
            if (memberLookup is null)
            {
                throw new InvalidOperationException(
                    $"Could not determine whether Discord inviter {userInvitedBy.UserId} in guild {guild.GuildId} is a bot."
                );
            }
            if (memberLookup.Status == DiscordMemberLookupStatusEnum.Unavailable)
            {
                throw new InvalidOperationException(
                    $"Could not determine whether Discord inviter {userInvitedBy.UserId} in guild {guild.GuildId} is a bot."
                );
            }
            if (isOwner || memberLookup.IsBot)
            {
                _logger.Debug(
                    "User {UserInvitedById} is either the owner or a bot in guild {GuildId}, skipping registration of user {UserJoinedId}",
                    userInvitedBy.UserId,
                    guild.GuildId,
                    userJoined.UserId
                );

                return false;
            }

            (bool leaderboardExists, Leaderboard? leaderboard) =
                await _leaderboardRepository.DoesInviteLeaderboardExistOnServerAsync(guild.GuildId);

            if (!leaderboardExists)
            {
                _logger.Debug(
                    "No invite leaderboard exists in guild {GuildId}, skipping registration of user {UserJoinedId}",
                    guild.GuildId,
                    userJoined.UserId
                );
                return false;
            }

            bool wasScoreAdded = await TryAddScoreOnceToLeaderboardAsync(
                userJoined.UserId,
                userInvitedBy.UserId,
                leaderboard!
            );

            if (!wasScoreAdded)
            {
                _logger.Debug(
                    "User {UserJoinedId} has already been invited by {UserInvitedById} on the invite leaderboard in guild {GuildId}, skipping registration",
                    userJoined.UserId,
                    userInvitedBy.UserId,
                    guild.GuildId
                );
                return false;
            }

            return true;
        }
    }
}
