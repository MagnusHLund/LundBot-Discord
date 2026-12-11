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

        public async Task<MemberLeaveChannelCreateResultEnum> CreateAsync(ulong channelId, ulong guildId)
        {
            MemberLeaveChannel channel = new MemberLeaveChannel(guildId, channelId);

            try
            {
                if (await _context.MemberLeaveChannels.AnyAsync(existing => existing.GuildId == guildId))
                {
                    return MemberLeaveChannelCreateResultEnum.AlreadyConfigured;
                }

                _context.MemberLeaveChannels.Add(channel);
                await _context.SaveChangesAsync();
                return MemberLeaveChannelCreateResultEnum.Created;
            }
            catch (DbUpdateException ex)
            {
                _context.Entry(channel).State = EntityState.Detached;

                try
                {
                    if (await _context.MemberLeaveChannels.AnyAsync(existing => existing.GuildId == guildId))
                    {
                        _logger.Information("Member-leave channel already exists for guild ID {GuildId}.", guildId);
                        return MemberLeaveChannelCreateResultEnum.AlreadyConfigured;
                    }
                }
                catch (Exception checkException)
                {
                    _logger.Error(
                        checkException,
                        "Failed checking for an existing member-leave channel after an insert failure for guild ID {GuildId}.",
                        guildId
                    );
                }

                _logger.Error(
                    ex,
                    "Error creating member-leave channel for channel ID {ChannelId} and guild ID {GuildId}.",
                    channelId,
                    guildId
                );
                return MemberLeaveChannelCreateResultEnum.Failed;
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
                return MemberLeaveChannelCreateResultEnum.Failed;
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

        public async Task<MemberLeaveChannelRemoveResultEnum> RemoveByGuildIdAsync(ulong guildId)
        {
            try
            {
                MemberLeaveChannel? channel = await _context.MemberLeaveChannels.FirstOrDefaultAsync(x =>
                    x.GuildId == guildId
                );

                if (channel is null)
                {
                    return MemberLeaveChannelRemoveResultEnum.NotFound;
                }

                _context.MemberLeaveChannels.Remove(channel);
                await _context.SaveChangesAsync();
                return MemberLeaveChannelRemoveResultEnum.Removed;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error deleting member-leave channel for guild ID {GuildId}.", guildId);
                return MemberLeaveChannelRemoveResultEnum.Failed;
            }
        }
    }
}
