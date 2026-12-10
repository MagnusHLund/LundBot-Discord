using DSharpPlus;
using DSharpPlus.Entities;
using DSharpPlus.EventArgs;
using LundBot.Application.Discord.Channels;
using LundBot.Application.Discord.Members;
using LundBot.Application.Discord.Roles;
using LundBot.Application.Features.Interaction;
using LundBot.Application.Features.MemberJoin;
using LundBot.Presentation.Discord.Interactions;

namespace LundBot.Presentation.Discord.Events.Interactions
{
    public sealed class ComponentInteractionCreatedHandler : IEventHandler<ComponentInteractionCreatedEventArgs>
    {
        private readonly IMemberJoinService _memberJoinService;
        private readonly IDiscordInteractionService _discordInteractionService;
        private readonly IDiscordMemberService _discordMemberService;
        private readonly IDiscordChannelService _discordChannelService;
        private readonly IDiscordRoleService _discordRoleService;

        private readonly ILogger _logger = Log.ForContext<ComponentInteractionCreatedHandler>();

        public ComponentInteractionCreatedHandler(
            IMemberJoinService memberJoinService,
            IDiscordInteractionService discordInteractionService,
            IDiscordMemberService discordMemberService,
            IDiscordChannelService discordChannelService,
            IDiscordRoleService discordRoleService
        )
        {
            _memberJoinService = memberJoinService;
            _discordInteractionService = discordInteractionService;
            _discordMemberService = discordMemberService;
            _discordChannelService = discordChannelService;
            _discordRoleService = discordRoleService;
        }

        public async Task HandleEventAsync(DiscordClient sender, ComponentInteractionCreatedEventArgs eventArgs)
        {
            _logger.Information(
                "Component interaction created: {CustomId} by {User} in Guild={Guild}",
                eventArgs.Id,
                eventArgs.User?.Username,
                eventArgs.Guild?.Id ?? 0
            );

            try
            {
                await RunInteractionAsync(eventArgs);
            }
            catch (Exception ex)
            {
                _logger.Error(
                    ex,
                    "Error handling component interaction: {CustomId} by {User} in Guild={Guild}",
                    eventArgs.Id,
                    eventArgs.User?.Username,
                    eventArgs.Guild?.Id ?? 0
                );
            }
        }

        private async Task RunInteractionAsync(ComponentInteractionCreatedEventArgs eventArgs)
        {
            string[] interactionParts = eventArgs.Id.Split(':');
            string interactionName = interactionParts[0] ?? eventArgs.Id;
            ulong targetId = 0;

            if (interactionParts.Length > 1)
            {
                if (!ulong.TryParse(interactionParts[1], out targetId))
                {
                    _logger.Error("Error parsing target ID from interaction: {InteractionId}", eventArgs.Id);

                    await _discordInteractionService.SendResponseAsync(
                        eventArgs.Interaction,
                        "Unable to parse target ID.",
                        true
                    );

                    return;
                }
            }

            // TODO: Make this switch statement prettier and able to expand with new interactions easily
            switch (interactionName)
            {
                case "memberJoin_hi":
                    object? targetMemberObject = await ExtractInteractionTarget(
                        eventArgs,
                        InteractionTargetsEnum.Member,
                        targetId
                    );

                    if (targetMemberObject is not DiscordMemberDto targetMember)
                    {
                        return;
                    }

                    await AuthorizeUserAndExecute(
                        eventArgs,
                        targetMember,
                        async () =>
                        {
                            return await _memberJoinService.HandleMemberJoinHiEventAsync(
                                eventArgs.User?.Id ?? 0,
                                targetMember.UserId,
                                eventArgs.Channel?.Id ?? 0,
                                eventArgs.Guild?.Id ?? 0
                            );
                        }
                    );
                    break;
                case "roleToggle":
                    object? targetRole = await ExtractInteractionTarget(
                        eventArgs,
                        InteractionTargetsEnum.Role,
                        targetId
                    );

                    if (targetRole is not DiscordRoleDto targetRoleDto)
                    {
                        return;
                    }

                    if (eventArgs.Guild is null || eventArgs.User is null)
                    {
                        await _discordInteractionService.SendResponseAsync(
                            eventArgs.Interaction,
                            "Role buttons can only be used by server members.",
                            true
                        );
                        return;
                    }

                    await eventArgs.Interaction.CreateResponseAsync(
                        DiscordInteractionResponseType.DeferredMessageUpdate
                    );

                    try
                    {
                        bool alreadyHasRole = await _discordRoleService.DoesMemberHaveRoleAsync(
                            eventArgs.User.Id,
                            eventArgs.Guild.Id,
                            targetRoleDto.RoleId
                        );

                        bool success;
                        if (alreadyHasRole)
                        {
                            success = await _discordRoleService.RemoveRoleFromMemberAsync(
                                eventArgs.Guild.Id,
                                eventArgs.User.Id,
                                targetRoleDto.RoleId
                            );
                        }
                        else if (targetRoleDto.HasAdministratorPermission)
                        {
                            await SendRoleToggleFollowUpAsync(
                                eventArgs.Interaction,
                                "This role cannot be assigned by a role button.",
                                targetRoleDto.RoleId,
                                eventArgs.User.Id,
                                eventArgs.Guild.Id
                            );
                            return;
                        }
                        else
                        {
                            success = await _discordRoleService.AssignRoleToMemberAsync(
                                eventArgs.Guild.Id,
                                eventArgs.User.Id,
                                targetRoleDto.RoleId
                            );
                        }

                        await SendRoleToggleFollowUpAsync(
                            eventArgs.Interaction,
                            success
                                ? alreadyHasRole
                                    ? $"The {targetRoleDto.Name} role has been removed."
                                    : $"The {targetRoleDto.Name} role has been assigned."
                                : "The role could not be changed. Please try again later.",
                            targetRoleDto.RoleId,
                            eventArgs.User.Id,
                            eventArgs.Guild.Id
                        );
                    }
                    catch (Exception ex)
                    {
                        _logger.Error(
                            ex,
                            "Failed to toggle role {RoleId} for member {MemberId} in guild {GuildId}.",
                            targetRoleDto.RoleId,
                            eventArgs.User.Id,
                            eventArgs.Guild.Id
                        );

                        await SendRoleToggleFollowUpAsync(
                            eventArgs.Interaction,
                            "The role could not be changed. Please try again later.",
                            targetRoleDto.RoleId,
                            eventArgs.User.Id,
                            eventArgs.Guild.Id
                        );
                    }
                    break;
                default:
                    await UnknownInteractionResponse(eventArgs);
                    break;
            }
        }

        private async Task SendRoleToggleFollowUpAsync(
            DiscordInteraction interaction,
            string message,
            ulong roleId,
            ulong memberId,
            ulong guildId
        )
        {
            bool sent = await _discordInteractionService.SendFollowUpAsync(interaction, message, true);
            if (!sent)
            {
                _logger.Warning(
                    "Failed to send role-toggle response for role {RoleId}, member {MemberId}, guild {GuildId}.",
                    roleId,
                    memberId,
                    guildId
                );
            }
        }

        private async Task<object?> ExtractInteractionTarget(
            ComponentInteractionCreatedEventArgs eventArgs,
            InteractionTargetsEnum targetType,
            ulong? id
        )
        {
            if (id is null || id == 0)
            {
                _logger.Error("Error parsing target ID from interaction: {InteractionId}", eventArgs.Id);
                await UnknownInteractionResponse(eventArgs);
                return null;
            }

            try
            {
                object? target = targetType switch
                {
                    InteractionTargetsEnum.Member => await _discordMemberService.GetMemberAsync(
                        id.Value,
                        eventArgs.Guild?.Id ?? 0
                    ),
                    InteractionTargetsEnum.Role => await _discordRoleService.GetRoleAsync(
                        id.Value,
                        eventArgs.Guild?.Id ?? 0
                    ),
                    InteractionTargetsEnum.Channel => await _discordChannelService.GetChannelAsync(id.Value),
                    _ => null,
                };

                if (target is null)
                {
                    await UnknownInteractionResponse(eventArgs);
                }

                return target;
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Error fetching target from interaction: {InteractionId}", eventArgs.Id);
                await _discordInteractionService.SendResponseAsync(
                    eventArgs.Interaction,
                    targetType == InteractionTargetsEnum.Member
                        ? "Unable to fetch target user. The user might not still be in the server."
                        : "Unable to fetch target. The target might not exist or you might not have permission to view it.",
                    true
                );
                return null;
            }
        }

        private async Task AuthorizeUserAndExecute(
            InteractionCreatedEventArgs eventArgs,
            DiscordMemberDto targetMember,
            Func<Task<bool>> action
        )
        {
            if (
                await NotifyUserUnauthorizedForOwnAction(
                    eventArgs.Interaction.User.Id,
                    targetMember.UserId,
                    eventArgs.Interaction
                )
            )
            {
                return;
            }

            await eventArgs.Interaction.CreateResponseAsync(DiscordInteractionResponseType.DeferredMessageUpdate);

            bool success = await action();

            if (!success)
            {
                await _discordInteractionService.SendFollowUpAsync(
                    eventArgs.Interaction,
                    "Action failed. Please try again later.",
                    true
                );
            }
        }

        private async Task UnknownInteractionResponse(ComponentInteractionCreatedEventArgs eventArgs)
        {
            _logger.Warning("Unknown interaction received: {InteractionId}", eventArgs.Id);

            string message = $"Unknown interaction! Please contact an administrator.";
            await _discordInteractionService.SendResponseAsync(eventArgs.Interaction, message, showOnlyToUser: true);
        }

        private async Task<bool> NotifyUserUnauthorizedForOwnAction(
            ulong userId,
            ulong targetUserId,
            DiscordInteraction interaction
        )
        {
            if (userId != targetUserId)
            {
                return false;
            }

            await _discordInteractionService.SendResponseAsync(
                interaction,
                "You are not authorized to use this interaction."
            );
            return true;
        }
    }
}
