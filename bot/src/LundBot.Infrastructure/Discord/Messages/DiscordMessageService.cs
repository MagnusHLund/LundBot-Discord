using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.Exceptions;
using LundBot.Application.Common.Exceptions;
using LundBot.Application.Discord.Interactions;
using LundBot.Application.Discord.Messages;
using LundBot.Infrastructure.Discord.Messages.Mappings;

namespace LundBot.Infrastructure.Discord.Messages
{
    public sealed class DiscordMessageService : IDiscordMessageService
    {
        private readonly DiscordClient _discordClient;

        private readonly ILogger _logger = Log.ForContext<DiscordMessageService>();

        public DiscordMessageService(DiscordClient discordClient)
        {
            _discordClient = discordClient;
        }

        public async Task<DiscordMessageDto?> GetMessageAsync(ulong messageId, ulong channelId)
        {
            _logger.Information(
                "Fetching message with ID {MessageId} from channel {ChannelId}...",
                messageId,
                channelId
            );

            try
            {
                DiscordChannel channel = await _discordClient.GetChannelAsync(channelId);
                DiscordMessage message = await channel.GetMessageAsync(messageId);

                if (message is null || message.Channel is null || message.Author is null)
                {
                    _logger.Warning(
                        "Message with ID {MessageId} not found in channel {ChannelId}.",
                        messageId,
                        channelId
                    );
                    return null;
                }

                return message.Map();
            }
            catch (NotFoundException)
            {
                _logger.Warning(
                    "Discord reported message with ID {MessageId} or channel {ChannelId} as not found.",
                    messageId,
                    channelId
                );
                return null;
            }
            catch (Exception ex)
            {
                _logger.Error(
                    ex,
                    "Failed to fetch message with ID {MessageId} from channel {ChannelId}",
                    messageId,
                    channelId
                );

                throw new DiscordServiceException(
                    $"Failed to fetch Discord message {messageId} from channel {channelId}.",
                    ex
                );
            }
        }

        public async Task<DiscordMessageDto?> SendMessageAsync(
            ulong channelId,
            DiscordMessageBuilderDto messageBuilderDto
        )
        {
            _logger.Information("Sending message to channel {ChannelId}...", channelId);

            try
            {
                DiscordMessageBuilder messageBuilder = DiscordMessageBuilderMapper.Map(messageBuilderDto);

                if (messageBuilderDto.StickerIds is not null)
                {
                    List<Task<DiscordMessageSticker>> stickerTasks = new List<Task<DiscordMessageSticker>>();

                    foreach (ulong sticker in messageBuilderDto.StickerIds)
                    {
                        stickerTasks.Add(_discordClient.GetStickerAsync(sticker));
                    }

                    DiscordMessageSticker[] stickers = await Task.WhenAll(stickerTasks);
                    messageBuilder.WithStickers(stickers);
                }

                DiscordChannel channel = await _discordClient.GetChannelAsync(channelId);
                DiscordMessage message = await channel.SendMessageAsync(messageBuilder);

                return message.Map();
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to send message to channel {ChannelId}", channelId);
                return null;
            }
        }

        public async Task<DiscordMessageDto?> CreateForumPostAsync(ulong channelId, string title, string content)
        {
            _logger.Information("Creating forum post in channel {ChannelId}...", channelId);

            try
            {
                DiscordChannel channel = await _discordClient.GetChannelAsync(channelId);
                if (channel is not DiscordForumChannel forumChannel)
                {
                    _logger.Warning("Channel {ChannelId} is not a forum channel.", channelId);
                    return null;
                }

                DiscordForumPostStarter starter = await forumChannel.CreateForumPostAsync(
                    new ForumPostBuilder().WithName(title).WithMessage(new DiscordMessageBuilder().WithContent(content))
                );

                return starter.Message.Map();
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to create forum post in channel {ChannelId}", channelId);
                return null;
            }
        }

        public async Task<DiscordMessageDto?> SendMessageWithComponentsAsync(
            ulong channelId,
            string content,
            IReadOnlyCollection<AbstractDiscordMessageComponentDto> components
        )
        {
            _logger.Information("Sending message with components to channel {ChannelId}...", channelId);

            try
            {
                DiscordChannel channel = await _discordClient.GetChannelAsync(channelId);
                DiscordMessageBuilder builder = new DiscordMessageBuilder().WithContent(content);

                AddComponentsToMessageBuilder(builder, components);

                DiscordMessage message = await channel.SendMessageAsync(builder);

                return message.Map();
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to send message with components to channel {ChannelId}", channelId);
                return null;
            }
        }

        public async Task<DiscordMessageDto?> ModifyMessageAsync(ulong messageId, ulong channelId, string newContent)
        {
            _logger.Information("Modifying message {MessageId} in channel {ChannelId}...", messageId, channelId);

            try
            {
                DiscordChannel channel = await _discordClient.GetChannelAsync(channelId);
                DiscordMessage message = await channel.GetMessageAsync(messageId);

                DiscordMessage modifiedMessage = await message.ModifyAsync(newContent);

                return modifiedMessage.Map();
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to modify message {MessageId} in channel {ChannelId}", messageId, channelId);
                return null;
            }
        }

        public async Task<bool> DeleteMessageAsync(ulong messageId, ulong channelId)
        {
            _logger.Information("Deleting message {MessageId} in channel {ChannelId}...", messageId, channelId);

            try
            {
                DiscordChannel channel = await _discordClient.GetChannelAsync(channelId);
                DiscordMessage message = await channel.GetMessageAsync(messageId);

                await message.DeleteAsync();

                return true;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to delete message {MessageId} in channel {ChannelId}", messageId, channelId);
                return false;
            }
        }

        private static void AddComponentsToMessageBuilder(
            DiscordMessageBuilder builder,
            IReadOnlyCollection<AbstractDiscordMessageComponentDto> components
        )
        {
            foreach (AbstractDiscordMessageComponentDto component in components)
            {
                switch (component)
                {
                    case DiscordButtonDto button:
                        builder.AddActionRowComponent(
                            new DiscordButtonComponent(
                                MapButtonStyle(button.ButtonStyle),
                                button.CustomId,
                                button.Label
                            )
                        );
                        break;

                    // This can be expanded. See AddComponentsToBuilder in the linked file for reference, https://github.com/MagnusHLund/LundBot-Discord/blob/2.4.2/bot/src/Services/Discord/DiscordMessageService.cs
                }
            }
        }

        private static DiscordButtonStyle MapButtonStyle(DiscordButtonStyleEnum buttonStyle)
        {
            return buttonStyle switch
            {
                DiscordButtonStyleEnum.Primary => DiscordButtonStyle.Primary,
                DiscordButtonStyleEnum.Secondary => DiscordButtonStyle.Secondary,
                DiscordButtonStyleEnum.Success => DiscordButtonStyle.Success,
                DiscordButtonStyleEnum.Danger => DiscordButtonStyle.Danger,
                _ => DiscordButtonStyle.Primary,
            };
        }
    }
}
