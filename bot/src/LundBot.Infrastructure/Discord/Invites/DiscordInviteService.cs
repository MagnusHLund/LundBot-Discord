using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.Exceptions;
using LundBot.Application.Discord.Invites;
using LundBot.Infrastructure.Discord.Invites.Mappings;

namespace LundBot.Infrastructure.Discord.Invites
{
    public sealed class DiscordInviteService : IDiscordInviteService
    {
        private readonly DiscordClient _discordClient;
        private readonly ILogger _logger = Log.ForContext<DiscordInviteService>();

        public DiscordInviteService(DiscordClient discordClient)
        {
            _discordClient = discordClient;
        }

        public async Task<DiscordInviteDto?> CreateNonExpiringUniqueInviteAsync(ulong channelId, string reason)
        {
            try
            {
                DiscordChannel channel = await _discordClient.GetChannelAsync(channelId);
                DiscordInvite invite = await channel.CreateInviteAsync(0, 0, false, true, reason);
                DiscordInviteDto mapped = invite.Map();
                return new DiscordInviteDto(
                    mapped.InviteCode,
                    mapped.Uses,
                    mapped.Inviter,
                    guildId: channel.GuildId,
                    maxAge: mapped.MaxAge,
                    expiresAt: mapped.ExpiresAt,
                    isRevoked: mapped.IsRevoked
                );
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to create a non-expiring invite for channel {ChannelId}.", channelId);
                return null;
            }
        }

        public async Task<DiscordInviteLookupDto> GetInviteAsync(string inviteCode)
        {
            try
            {
                DiscordInvite invite = await _discordClient.GetInviteByCodeAsync(inviteCode);
                return new DiscordInviteLookupDto(
                    DiscordInviteLookupStatusEnum.Found,
                    invite.Map()
                );
            }
            catch (NotFoundException)
            {
                return new DiscordInviteLookupDto(
                    DiscordInviteLookupStatusEnum.NotFound,
                    null
                );
            }
            catch (Exception ex)
            {
                _logger.Warning(ex, "Failed to resolve Discord invite {InviteCode}.", inviteCode);
                return new DiscordInviteLookupDto(
                    DiscordInviteLookupStatusEnum.Unavailable,
                    null
                );
            }
        }
    }
}
