using LundBot.Application.Discord.Channels;
using LundBot.Application.Discord.Messages;
using LundBot.Domain.MemberLeave;

namespace LundBot.Application.Features.MemberLeave
{
    public sealed class MemberLeaveService : IMemberLeaveService
    {
        private readonly IMemberLeaveChannelRepository _memberLeaveChannelRepository;
        private readonly IDiscordChannelService _discordChannelService;
        private readonly IDiscordMessageService _discordMessageService;
        private readonly ILogger _logger = Log.ForContext<MemberLeaveService>();

        public MemberLeaveService(
            IMemberLeaveChannelRepository memberLeaveChannelRepository,
            IDiscordChannelService discordChannelService,
            IDiscordMessageService discordMessageService
        )
        {
            _memberLeaveChannelRepository = memberLeaveChannelRepository;
            _discordChannelService = discordChannelService;
            _discordMessageService = discordMessageService;
        }

        public async Task<MemberLeaveChannelCreateResultEnum> CreateChannelAsync(ulong channelId, ulong guildId)
        {
            DiscordChannelDto? channel = await _discordChannelService.GetChannelAsync(channelId);
            if (channel is null || channel.GuildId != guildId || !channel.CanSendMessages)
            {
                _logger.Warning(
                    "Cannot configure member-leave notifications for guild {GuildId} with channel {ChannelId}: the channel is missing, belongs to another guild, or cannot receive messages.",
                    guildId,
                    channelId
                );
                return MemberLeaveChannelCreateResultEnum.InvalidChannel;
            }

            return await _memberLeaveChannelRepository.CreateAsync(channelId, guildId);
        }

        public Task<MemberLeaveChannelRemoveResultEnum> RemoveChannelAsync(ulong guildId)
        {
            return _memberLeaveChannelRepository.RemoveByGuildIdAsync(guildId);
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
