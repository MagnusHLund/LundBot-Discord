using DSharpPlus;
using DSharpPlus.EventArgs;
using LundBot.Application.Features.MemberLeave;

namespace LundBot.Presentation.Discord.Events.Members
{
    public sealed class GuildMemberRemovedHandler : IEventHandler<GuildMemberRemovedEventArgs>
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger _logger = Log.ForContext<GuildMemberRemovedHandler>();

        public GuildMemberRemovedHandler(IServiceProvider serviceProvider)
        {
            _serviceProvider = serviceProvider;
        }

        public async Task HandleEventAsync(DiscordClient sender, GuildMemberRemovedEventArgs eventArgs)
        {
            _logger.Information(
                "Processing member leave for user {UserId} in guild {GuildId}.",
                eventArgs.Member.Id,
                eventArgs.Guild.Id
            );

            using var scope = _serviceProvider.CreateScope();
            var memberLeaveService = scope.ServiceProvider.GetRequiredService<IMemberLeaveService>();

            bool notified = await memberLeaveService.NotifyMemberLeftAsync(
                eventArgs.Guild.Id,
                eventArgs.Member.Id,
                eventArgs.Member.Username
            );

            if (!notified)
            {
                _logger.Warning(
                    "Member-leave notification could not be sent for user {UserId} in guild {GuildId}.",
                    eventArgs.Member.Id,
                    eventArgs.Guild.Id
                );
            }
        }
    }
}
