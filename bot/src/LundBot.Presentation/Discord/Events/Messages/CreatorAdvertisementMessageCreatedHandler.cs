using DSharpPlus;
using DSharpPlus.EventArgs;
using LundBot.Application.Discord.Messages;
using LundBot.Application.Discord.Users;
using LundBot.Application.Features.Creators;

namespace LundBot.Presentation.Discord.Events.Messages
{
    public sealed class CreatorAdvertisementMessageCreatedHandler : IEventHandler<MessageCreatedEventArgs>
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger _logger = Log.ForContext<CreatorAdvertisementMessageCreatedHandler>();

        public CreatorAdvertisementMessageCreatedHandler(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public async Task HandleEventAsync(DiscordClient sender, MessageCreatedEventArgs eventArgs)
        {
            var message = eventArgs.Message;
            if (eventArgs.Author.IsBot || eventArgs.Guild is null)
            {
                return;
            }

            using var scope = _serviceProvider.CreateScope();
            var creatorService = scope.ServiceProvider.GetRequiredService<ICreatorService>();
            var messageService = scope.ServiceProvider.GetRequiredService<IDiscordMessageService>();
            var userService = scope.ServiceProvider.GetRequiredService<IDiscordUserService>();
            var validation = await creatorService.ValidateAdvertisementAsync(
                eventArgs.Guild.Id,
                eventArgs.Channel.Id,
                eventArgs.Author.Id,
                message.Content ?? string.Empty,
                message.Id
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

            bool deleted = await messageService.DeleteMessageAsync(message.Id, message.ChannelId);
            if (!deleted)
            {
                _logger.Warning(
                    "Invalid creator advertisement {MessageId} by Discord user {UserId} could not be deleted.",
                    message.Id,
                    eventArgs.Author.Id
                );
            }

            string messagePrefix = deleted
                ? "Your post was removed from the creator advertising channel."
                : "Your post did not meet the advertising requirements, but Lundbot could not remove it. Please delete it yourself.";
            await userService.SendDirectMessageAsync(eventArgs.Author.Id, $"{messagePrefix} {validation.Reason}");
        }
    }
}
