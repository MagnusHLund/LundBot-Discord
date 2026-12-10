using DSharpPlus;
using DSharpPlus.EventArgs;
using LundBot.Application.Discord.Roles;
using LundBot.Application.Features.MemberJoin;
using LundBot.Application.Features.Moderation;

namespace LundBot.Presentation.Discord.Events.Members
{
    public sealed class GuildMemberUpdatedHandler : IEventHandler<GuildMemberUpdatedEventArgs>
    {
        private readonly IModerationActionService _moderationActionsService;
        private readonly IMemberJoinService _memberJoinService;

        private readonly ILogger _logger = Log.ForContext<GuildMemberUpdatedHandler>();

        public GuildMemberUpdatedHandler(
            IModerationActionService moderationActionsService,
            IMemberJoinService memberJoinService
        )
        {
            _moderationActionsService = moderationActionsService;
            _memberJoinService = memberJoinService;
        }

        public async Task HandleEventAsync(DiscordClient sender, GuildMemberUpdatedEventArgs eventArgs)
        {
            _logger.Information(
                "Member updated: {UserName} ({UserId}) in guild {GuildName} ({GuildId})",
                eventArgs.Member.Username,
                eventArgs.Member.Id,
                eventArgs.Guild.Name,
                eventArgs.Guild.Id
            );

            IReadOnlyList<DiscordRoleDto>? memberRoles = eventArgs
                .Member.Roles.Select(role => new DiscordRoleDto(role.Id, role.Name))
                .ToList();

            bool kicked = await _moderationActionsService.KickUserDueToRoleAssignmentAsync(
                eventArgs.Guild.Id,
                eventArgs.Member.Id,
                memberRoles
            );

            if (kicked)
            {
                bool welcomeMessageRemoved = await _memberJoinService.RemoveWelcomeMessageAsync(
                    eventArgs.Guild.Id,
                    eventArgs.Member.Id
                );
                if (!welcomeMessageRemoved)
                {
                    _logger.Warning(
                        "Member {UserId} was kicked from guild {GuildId}, but their welcome message could not be removed.",
                        eventArgs.Member.Id,
                        eventArgs.Guild.Id
                    );
                }
            }
        }
    }
}
