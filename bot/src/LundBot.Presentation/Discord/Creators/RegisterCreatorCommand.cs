using System.ComponentModel;
using DSharpPlus.Commands;
using DSharpPlus.Commands.ArgumentModifiers;
using DSharpPlus.Commands.ContextChecks;
using DSharpPlus.Entities;
using LundBot.Application.Features.Creators;
using LundBot.Application.Features.Creators.Dtos;
using LundBot.Domain.Creators;
using LundBot.Presentation.Discord.Bot;
using LundBot.Presentation.Discord.Interactions;

namespace LundBot.Presentation.Discord.Creators
{
    public sealed class RegisterCreatorCommand : AbstractBaseCommand
    {
        private readonly ICreatorService _creatorService;
        private readonly ILogger _logger = Log.ForContext<RegisterCreatorCommand>();

        public RegisterCreatorCommand(
            IDiscordInteractionService discordInteractionService,
            ICreatorService creatorService
        )
            : base(discordInteractionService)
        {
            _creatorService = creatorService;
        }

        [Command("creator-register")]
        [Description("Registers a member's Twitch, YouTube, or Kick account and creates their non-expiring Discord invite.")]
        [RequirePermissions(DiscordPermission.Administrator)]
        public async Task RegisterAsync(
            CommandContext context,
            [Parameter("creator")]
            [Description("The member being registered as a creator.")]
                DiscordMember creatorMember,
            [Parameter("platform")]
                [Description("The creator's platform.")]
                CreatorPlatformEnum platform,
            [Parameter("account")]
            [Description("Twitch or Kick channel URL/name, or YouTube channel ID, @handle, or channel URL.")]
            [MinMaxLength(1, 256)]
                string account
        )
        {
            if (!await IsCommandSentFromGuild(context))
            {
                return;
            }

            if (!Enum.IsDefined(platform))
            {
                await SendResponseAsync(context, "Choose Twitch, YouTube, or Kick as the platform.");
                return;
            }

            if (!await DeferResponseAsync(context))
            {
                return;
            }

            CreatorRegistrationResultDto result;
            try
            {
                result = await _creatorService.RegisterAsync(
                    context.Guild!.Id,
                    creatorMember.Id,
                    platform,
                    account
                );
            }
            catch (Exception ex)
            {
                _logger.Error(
                    ex,
                    "Failed to register {Platform} creator account for Discord user {DiscordUserId}.",
                    platform,
                    creatorMember.Id
                );
                await EditResponseAsync(context, "I could not complete creator registration. Please try again later.");
                return;
            }

            string response = result.Status switch
            {
                CreatorRegistrationStatusEnum.Registered => BuildSuccessResponse(result, creatorMember),
                CreatorRegistrationStatusEnum.AlreadyRegistered =>
                    $"{creatorMember.Mention} already has a {platform} account registered. Unregister it before adding another.",
                CreatorRegistrationStatusEnum.AccountAlreadyRegistered =>
                    "That streaming account is already registered in this server.",
                CreatorRegistrationStatusEnum.SettingsNotConfigured =>
                    "Creator registration is not configured yet. Ask an administrator to set the advertising channel through the server API.",
                CreatorRegistrationStatusEnum.ProviderNotConfigured =>
                    $"The {platform} integration is not configured yet. Ask a server administrator to configure it.",
                CreatorRegistrationStatusEnum.InvalidAccount =>
                    $"I could not find that {platform} account. Check the username, channel ID, or URL and try again.",
                _ => "I could not complete creator registration. Please try again later.",
            };

            await EditResponseAsync(context, response);
        }

        private static string BuildSuccessResponse(CreatorRegistrationResultDto result, DiscordMember creatorMember)
        {
            string response =
                $"Registered **{result.AccountDisplayName}** for {creatorMember.Mention}. Send them this invite and ask them to add it to their Twitch channel description/About text, Kick channel description, or YouTube video description: {result.InviteUrl}";

            if (!result.RoleAssigned)
            {
                response += $"\n{creatorMember.Mention} is registered, but Lundbot could not assign the Creator role. Please assign it manually.";
            }

            return response;
        }
    }
}
