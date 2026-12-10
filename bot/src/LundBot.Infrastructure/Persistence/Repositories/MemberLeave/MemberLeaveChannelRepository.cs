using LundBot.Application.Common.Exceptions;
using LundBot.Application.Features.MemberLeave;
using LundBot.Domain.MemberLeave;
using Microsoft.EntityFrameworkCore;

namespace LundBot.Infrastructure.Persistence.Repositories.MemberLeave
{
    public sealed class MemberLeaveChannelRepository : IMemberLeaveChannelRepository
    {
        private readonly LundBotDbContext _context;
        private readonly ILogger _logger = Log.ForContext<MemberLeaveChannelRepository>();

        public MemberLeaveChannelRepository(LundBotDbContext context)
        {
            _context = context;
        }

        public async Task<MemberLeaveChannel?> CreateAsync(ulong channelId, ulong guildId)
        {
            MemberLeaveChannel channel = new MemberLeaveChannel(guildId, channelId);

            try
            {
                _context.MemberLeaveChannels.Add(channel);
                await _context.SaveChangesAsync();
                return channel;
            }
            catch (Exception ex)
            {
                _context.Entry(channel).State = EntityState.Detached;
                _logger.Error(
                    ex,
                    "Error creating member-leave channel for channel ID {ChannelId} and guild ID {GuildId}.",
                    channelId,
                    guildId
                );
                return null;
            }
        }

        public async Task<MemberLeaveChannel?> GetByGuildIdAsync(ulong guildId)
        {
            try
            {
                return await _context.MemberLeaveChannels.AsNoTracking().FirstOrDefaultAsync(x => x.GuildId == guildId);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error retrieving member-leave channel for guild ID {GuildId}.", guildId);
                throw new RepositoryException($"Failed to retrieve the member-leave channel for guild {guildId}.", ex);
            }
        }

        public async Task<bool> RemoveByGuildIdAsync(ulong guildId)
        {
            try
            {
                MemberLeaveChannel? channel = await _context.MemberLeaveChannels.FirstOrDefaultAsync(x =>
                    x.GuildId == guildId
                );

                if (channel is null)
                {
                    return false;
                }

                _context.MemberLeaveChannels.Remove(channel);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error deleting member-leave channel for guild ID {GuildId}.", guildId);
                return false;
            }
        }
    }
}
