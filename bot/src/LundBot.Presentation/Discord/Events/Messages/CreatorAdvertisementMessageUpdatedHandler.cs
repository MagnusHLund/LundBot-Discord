using DSharpPlus;
using DSharpPlus.EventArgs;
using LundBot.Application.Discord.Messages;
using LundBot.Application.Discord.Users;
using LundBot.Application.Features.Creators;
using LundBot.Application.Features.Creators.Dtos;

namespace LundBot.Presentation.Discord.Events.Messages
{
    public sealed class CreatorAdvertisementMessageUpdatedHandler : IEventHandler<MessageUpdatedEventArgs>
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger _logger = Log.ForContext<CreatorAdvertisementMessageUpdatedHandler>();

        public CreatorAdvertisementMessageUpdatedHandler(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public async Task HandleEventAsync(DiscordClient sender, MessageUpdatedEventArgs eventArgs)
        {
            if (eventArgs.Author.IsBot || eventArgs.Guild is null)
            {
                return;
            }

            using var scope = _serviceProvider.CreateScope();
            ICreatorService creatorService = scope.ServiceProvider.GetRequiredService<ICreatorService>();
            IDiscordMessageService messageService = scope.ServiceProvider.GetRequiredService<IDiscordMessageService>();
            IDiscordUserService userService = scope.ServiceProvider.GetRequiredService<IDiscordUserService>();
            CreatorAdvertisementValidationDto validation = await creatorService.ValidateAdvertisementEditAsync(
                eventArgs.Guild.Id,
                eventArgs.Channel.Id,
                eventArgs.Author.Id,
                eventArgs.Message.Content ?? string.Empty,
                eventArgs.Message.Id
            );

            if (validation.ShouldRetry)
            {
                await userService.SendDirectMessageAsync(
                    eventArgs.Author.Id,
                    $"{validation.Reason} Lundbot will not delete this post."
                );
                return;
            }

            if (!validation.ShouldDelete)
            {
                return;
            }

            DiscordMessageDto? currentMessage = await messageService.GetMessageAsync(
                eventArgs.Message.Id,
                eventArgs.Message.ChannelId
            );
            if (currentMessage is not null)
            {
                CreatorAdvertisementValidationDto currentValidation =
                    await creatorService.ValidateAdvertisementEditAsync(
                        eventArgs.Guild.Id,
                        eventArgs.Channel.Id,
                        eventArgs.Author.Id,
                        currentMessage.Content,
                        eventArgs.Message.Id
                    );
                if (!currentValidation.ShouldDelete)
                {
                    return;
                }
            }

            bool deleted = await messageService.DeleteMessageAsync(eventArgs.Message.Id, eventArgs.Message.ChannelId);
            if (deleted)
            {
                try
                {
                    await creatorService.ClearAcceptedAdvertisementAsync(
                        eventArgs.Guild.Id,
                        eventArgs.Author.Id,
                        eventArgs.Message.Id
                    );
                }
                catch (Exception ex)
                {
                    _logger.Warning(
                        ex,
                        "Could not clear accepted advertisement state for message {MessageId} after deletion.",
                        eventArgs.Message.Id
                    );
                }
            }
            if (!deleted)
            {
                _logger.Warning(
                    "Invalid edited creator advertisement {MessageId} by Discord user {UserId} could not be deleted.",
                    eventArgs.Message.Id,
                    eventArgs.Author.Id
                );
            }

            string messagePrefix = deleted
                ? "Your edited post was removed from the creator advertising channel."
                : "Your edited post did not meet the advertising requirements, but Lundbot could not remove it. Please delete it yourself.";
            await userService.SendDirectMessageAsync(eventArgs.Author.Id, $"{messagePrefix} {validation.Reason}");
        }
    }
}
