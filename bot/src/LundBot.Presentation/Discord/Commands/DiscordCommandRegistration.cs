using DSharpPlus;
using DSharpPlus.Commands;
using LundBot.Presentation.Config;
using LundBot.Presentation.Discord.Bot;
using LundBot.Presentation.Discord.Creators;
using LundBot.Presentation.Discord.InfiniteWarfare.Maps;
using LundBot.Presentation.Discord.Leaderboards.Commands;
using LundBot.Presentation.Discord.Messages;
using LundBot.Presentation.Discord.RoleButtons;
using Microsoft.Extensions.Options;

namespace LundBot.Presentation.Discord.Commands
{
    public sealed class DiscordCommandRegistration : IDiscordCommandRegistration
    {
        private readonly DiscordCommandConfig _discordConfig;
        private readonly CommandsExtension _commands;

        private readonly ILogger _logger = Log.ForContext<DiscordCommandRegistration>();

        public DiscordCommandRegistration(IOptions<DiscordCommandConfig> discordConfig, CommandsExtension commands)
        {
            _discordConfig = discordConfig.Value;
            _commands = commands;
        }

        public async Task<bool> RegisterCommandsAsync()
        {
            List<ulong?> guildIds = _discordConfig.FastUpdateGuildIds.Select(id => (ulong?)id).ToList();

            if (_discordConfig.ShouldRegisterGlobalCommands)
            {
                guildIds.Add(null); // Add null to register global commands
            }

            bool success = true;

            foreach (ulong? guildId in guildIds)
            {
                _logger.Information(
                    "Registering commands for guild {GuildId}…",
                    guildId == null ? "GLOBAL" : guildId.Value.ToString()
                );

                try
                {
                    AddCommands(_commands, guildId);
                }
                catch (Exception ex)
                {
                    _logger.Error(
                        ex,
                        "Failed to register commands for guild {GuildId}",
                        guildId == null ? "GLOBAL" : guildId.Value.ToString()
                    );

                    success = false;
                }
            }

            return success;
        }

        private static void AddCommands(CommandsExtension commands, ulong? guildId = null)
        {
            if (guildId is null)
            {
                commands.AddCommands<CreateLeaderboardCommand>();
                commands.AddCommands<PingCommand>();
                commands.AddCommands<RandomMapCommand>();
                commands.AddCommands<WarnOnLeaderboardCommand>();
                commands.AddCommands<RemoveLeaderboardCommand>();
                commands.AddCommands<UpvoteUserOnLeaderboardCommand>();
                commands.AddCommands<CreateRoleButtonCommand>();
                commands.AddCommands<RemoveRoleButtonCommand>();
                commands.AddCommands<PostMessageCommand>();
                commands.AddCommands<PostForumCommand>();
                commands.AddCommands<EditMessageCommand>();
                commands.AddCommands<RemoveMessageCommand>();
                commands.AddCommands<ConfigureCreatorsCommand>();
                commands.AddCommands<SetCreatorCooldownCommand>();
                commands.AddCommands<RegisterCreatorCommand>();
                commands.AddCommands<UnregisterCreatorCommand>();
                commands.AddCommands<ListCreatorInvitesCommand>();

                return;
            }

            commands.AddCommands<CreateLeaderboardCommand>(guildId.Value);
            commands.AddCommands<PingCommand>(guildId.Value);
            commands.AddCommands<RandomMapCommand>(guildId.Value);
            commands.AddCommands<WarnOnLeaderboardCommand>(guildId.Value);
            commands.AddCommands<RemoveLeaderboardCommand>(guildId.Value);
            commands.AddCommands<UpvoteUserOnLeaderboardCommand>(guildId.Value);
            commands.AddCommands<CreateRoleButtonCommand>(guildId.Value);
            commands.AddCommands<RemoveRoleButtonCommand>(guildId.Value);
            commands.AddCommands<PostMessageCommand>(guildId.Value);
            commands.AddCommands<PostForumCommand>(guildId.Value);
            commands.AddCommands<EditMessageCommand>(guildId.Value);
            commands.AddCommands<RemoveMessageCommand>(guildId.Value);
            commands.AddCommands<ConfigureCreatorsCommand>(guildId.Value);
            commands.AddCommands<SetCreatorCooldownCommand>(guildId.Value);
            commands.AddCommands<RegisterCreatorCommand>(guildId.Value);
            commands.AddCommands<UnregisterCreatorCommand>(guildId.Value);
            commands.AddCommands<ListCreatorInvitesCommand>(guildId.Value);
        }
    }
}
