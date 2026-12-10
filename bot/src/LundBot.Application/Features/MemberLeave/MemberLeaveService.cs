using LundBot.Application.Discord.Messages;
using LundBot.Domain.MemberLeave;

namespace LundBot.Application.Features.MemberLeave
{
    public sealed class MemberLeaveService : IMemberLeaveService
    {
        private readonly IMemberLeaveChannelRepository _memberLeaveChannelRepository;
        private readonly IDiscordMessageService _discordMessageService;
        private readonly ILogger _logger = Log.ForContext<MemberLeaveService>();

        public MemberLeaveService(
            IMemberLeaveChannelRepository memberLeaveChannelRepository,
            IDiscordMessageService discordMessageService
        )
        {
            _memberLeaveChannelRepository = memberLeaveChannelRepository;
            _discordMessageService = discordMessageService;
        }

        public async Task<bool> CreateChannelAsync(ulong channelId, ulong guildId)
        {
            MemberLeaveChannel? channel = await _memberLeaveChannelRepository.CreateAsync(channelId, guildId);
            return channel is not null;
        }

        public async Task<bool> RemoveChannelAsync(ulong guildId)
        {
            bool success = await _memberLeaveChannelRepository.RemoveByGuildIdAsync(guildId);
            return success;
        }

        public async Task<bool> NotifyMemberLeftAsync(ulong guildId, ulong userId, string username)
        {
            MemberLeaveChannel? channel = await _memberLeaveChannelRepository.GetByGuildIdAsync(guildId);
            if (channel is null)
            {
                _logger.Debug("No member-leave channel configured for guild {GuildId}.", guildId);
                return true;
            }

            DiscordMessageDto? message = await _discordMessageService.SendMessageAsync(
                channel.ChannelId,
                new DiscordMessageBuilderDto($"**{username}** (<@{userId}>) left the server.")
            );

            if (message is null)
            {
                _logger.Warning(
                    "Failed to send member-leave notification for user {UserId} in guild {GuildId}.",
                    userId,
                    guildId
                );
                return false;
            }

            return true;
        }
    }
}
