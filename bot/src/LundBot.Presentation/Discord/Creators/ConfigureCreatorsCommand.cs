using System.ComponentModel;
using DSharpPlus.Commands;
using DSharpPlus.Commands.ContextChecks;
using DSharpPlus.Entities;
using LundBot.Application.Features.Creators;
using LundBot.Presentation.Discord.Bot;
using LundBot.Presentation.Discord.Interactions;

namespace LundBot.Presentation.Discord.Creators
{
    public sealed class ConfigureCreatorsCommand : AbstractBaseCommand
    {
        private readonly ICreatorService _creatorService;

        public ConfigureCreatorsCommand(IDiscordInteractionService discordInteractionService, ICreatorService creatorService)
            : base(discordInteractionService)
        {
            _creatorService = creatorService;
        }

        [Command("configure-creators")]
        [Description("Configures the role assigned to registered creators.")]
        [RequirePermissions(DiscordPermission.Administrator)]
        public async Task ConfigureCreatorsAsync(
            CommandContext context,
            [Parameter("creator-role")]
            [Description("The role assigned when a member registers as a creator.")]
                DiscordRole creatorRole
        )
        {
            if (!await IsCommandSentFromGuild(context))
            {
                return;
            }

            DiscordGuild guild = context.Guild!;
            if (
                creatorRole.Id == guild.Id
                || creatorRole.IsManaged
                || creatorRole.Permissions.HasPermission(DiscordPermission.Administrator)
            )
            {
                await SendResponseAsync(context, "Choose a normal, non-managed role for creators.");
                return;
            }

            DiscordMember botMember = guild.CurrentMember;
            if (!botMember.Permissions.HasPermission(DiscordPermission.ManageRoles))
            {
                await SendResponseAsync(context, "Lundbot needs Manage Roles to assign the Creator role.");
                return;
            }

            if (creatorRole.Position >= botMember.Roles.Max(role => role.Position))
            {
                await SendResponseAsync(context, "The Creator role must be below Lundbot's highest role.");
                return;
            }

            await TaskWithErrorHandlingAsync(
                context,
                () => _creatorService.ConfigureCreatorRoleAsync(guild.Id, creatorRole.Id),
                $"Creator role configured as {creatorRole.Mention}. The advertising channel is managed through the server API."
            );
        }
    }
}
