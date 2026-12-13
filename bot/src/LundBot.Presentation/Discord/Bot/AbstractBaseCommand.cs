using DSharpPlus.Commands;
using DSharpPlus.Commands.Processors.SlashCommands;
using LundBot.Application.Common.Exceptions;
using LundBot.Application.Common.Validation;
using LundBot.Presentation.Discord.Interactions;

namespace LundBot.Presentation.Discord.Bot
{
    public abstract class AbstractBaseCommand
    {
        private readonly IDiscordInteractionService _discordInteractionService;

        private readonly ILogger _logger = Log.ForContext<AbstractBaseCommand>();

        public AbstractBaseCommand(IDiscordInteractionService discordInteractionService)
        {
            _discordInteractionService = discordInteractionService;
        }

        private protected async Task<bool> IsCommandSentFromGuild(CommandContext context)
        {
            return await _discordInteractionService.IsCommandSentFromGuild(context);
        }

        private protected async Task SendResponseAsync(
            CommandContext context,
            string content,
            bool showOnlyToUser = true
        )
        {
            await _discordInteractionService.SendResponseAsync(context, content, showOnlyToUser);
        }

        private protected async Task<bool> DeferResponseAsync(CommandContext context)
        {
            return await _discordInteractionService.DeferResponseAsync(context);
        }

        private protected async Task<bool> EditResponseAsync(CommandContext context, string message)
        {
            return await _discordInteractionService.EditResponseAsync(context, message);
        }

        private protected async Task<bool> SendFollowUpAsync(CommandContext context, string message)
        {
            return await _discordInteractionService.SendFollowUpAsync(context.As<SlashCommandContext>().Interaction, message);
        }

        private protected async Task<bool> IsValidDiscordIdAsync(
            CommandContext context,
            ulong id,
            string parameterName
        )
        {
            if (ValidationUtils.IsValidDiscordId(id))
            {
                return true;
            }

            await SendResponseAsync(context, $"The {parameterName} must be a valid Discord ID.");
            return false;
        }

        private protected async Task TaskWithErrorHandlingAsync(
            CommandContext context,
            Func<Task<bool>> action,
            string successMessage = "Command executed successfully.",
            string failureMessage = "The command could not be completed. Please try again later."
        )
        {
            try
            {
                if (!await _discordInteractionService.DeferResponseAsync(context))
                {
                    _logger.Error("Failed to defer response for command {CommandName}.", context.Command?.Name);
                    return;
                }

                bool success = await action();
                await _discordInteractionService.EditResponseAsync(
                    context,
                    success ? successMessage : failureMessage
                );
            }
            catch (CommandException ex)
            {
                await _discordInteractionService.EditResponseAsync(context, ex.GetMessage());
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Unhandled error while executing command {CommandName}", context.Command?.Name);
                await _discordInteractionService.EditResponseAsync(
                    context,
                    "An error occurred while processing your command. Please try again later."
                );
            }
        }

        private protected async Task TaskWithErrorHandlingAsync(
            CommandContext context,
            Func<Task<bool>> action,
            string successMessage = "Command executed successfully."
        )
        {
            try
            {
                if (!await _discordInteractionService.DeferResponseAsync(context))
                {
                    _logger.Error("Failed to defer response for command {CommandName}.", context.Command?.Name);
                    return;
                }

                bool success = await action();

                if (!success)
                {
                    await _discordInteractionService.EditResponseAsync(
                        context,
                        "An error occurred while processing your command. Please try again later."
                    );
                    return;
                }

                await _discordInteractionService.EditResponseAsync(context, successMessage);
            }
            catch (CommandException ex)
            {
                await _discordInteractionService.EditResponseAsync(context, ex.GetMessage());
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Unhandled error while executing command {CommandName}", context.Command?.Name);
                await _discordInteractionService.EditResponseAsync(
                    context,
                    "An error occurred while processing your command. Please try again later."
                );
            }
        }
    }
}
