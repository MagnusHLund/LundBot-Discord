using DSharpPlus;
using DSharpPlus.Entities;
using LundBot.Application.Discord.Roles;
using LundBot.Infrastructure.Discord.Roles.Mappings;

namespace LundBot.Infrastructure.Discord.Roles
{
    public sealed class DiscordRoleService : IDiscordRoleService
    {
        private readonly DiscordClient _discordClient;

        private readonly ILogger _logger = Log.ForContext<DiscordRoleService>();

        public DiscordRoleService(DiscordClient discordClient)
        {
            _discordClient = discordClient;
        }

        public async Task<IReadOnlyList<DiscordRoleDto>?> GetAllRolesForMemberAsync(ulong memberId, ulong guildId)
        {
            try
            {
                DiscordGuild guild = await _discordClient.GetGuildAsync(guildId);
                DiscordMember member = await guild.GetMemberAsync(memberId);

                return member.Roles.Select(role => DiscordRoleMapper.Map(role)).ToList();
            }
            catch (Exception ex)
            {
                _logger.Error(
                    ex,
                    "Failed to get all roles for member {MemberId} in guild {GuildId}",
                    memberId,
                    guildId
                );
                throw;
            }
        }

        public async Task<bool> DoesMemberHaveRoleAsync(ulong memberId, ulong guildId, ulong roleId)
        {
            _logger.Debug(
                "Checking if member {MemberId} has role {RoleId} in guild {GuildId}...",
                memberId,
                roleId,
                guildId
            );

            try
            {
                DiscordGuild guild = await _discordClient.GetGuildAsync(guildId);
                DiscordMember member = await guild.GetMemberAsync(memberId);

                return member.Roles.Any(role => role.Id == roleId);
            }
            catch (Exception ex)
            {
                _logger.Error(
                    ex,
                    "Failed to check if member {MemberId} has role {RoleId} in guild {GuildId}",
                    memberId,
                    roleId,
                    guildId
                );
                throw;
            }
        }

        public async Task<bool> IsMemberAdministratorAsync(ulong memberId, ulong guildId)
        {
            _logger.Debug(
                "Checking if member with ID {MemberId} is an admin in guild {GuildId}...",
                memberId,
                guildId
            );

            try
            {
                DiscordGuild guild = await _discordClient.GetGuildAsync(guildId);
                DiscordMember member = await guild.GetMemberAsync(memberId);

                return member.Permissions.HasPermission(DiscordPermission.Administrator);
            }
            catch (Exception ex)
            {
                _logger.Error(
                    ex,
                    "Failed to check if member with ID {MemberId} is an admin in guild {GuildId}",
                    memberId,
                    guildId
                );
                throw;
            }
        }

        public async Task<bool> IsMemberOwnerAsync(ulong memberId, ulong guildId)
        {
            _logger.Debug(
                "Checking if member with ID {MemberId} is the owner of guild {GuildId}...",
                memberId,
                guildId
            );

            try
            {
                DiscordGuild guild = await _discordClient.GetGuildAsync(guildId);
                DiscordMember member = await guild.GetMemberAsync(memberId);

                if (guild.OwnerId == memberId)
                {
                    return true;
                }

                DiscordRole? role = guild.Roles.Values.FirstOrDefault(x =>
                    string.Equals(x.Name, "owner", StringComparison.OrdinalIgnoreCase)
                );

                if (role is null)
                {
                    return false;
                }

                return await DoesMemberHaveRoleAsync(memberId, guildId, role.Id);
            }
            catch (Exception ex)
            {
                _logger.Error(
                    ex,
                    "Failed to check if member with ID {MemberId} is the owner of guild {GuildId}",
                    memberId,
                    guildId
                );
                throw;
            }
        }

        public async Task<DiscordMemberLookupDto> IsMemberABotAsync(ulong memberId, ulong guildId)
        {
            _logger.Debug(
                "Checking if member with ID {MemberId} is a bot in guild {GuildId}...",
                memberId,
                guildId
            );

            try
            {
                DiscordGuild guild = await _discordClient.GetGuildAsync(guildId);
                DiscordMember member = await guild.GetMemberAsync(memberId);

                return new DiscordMemberLookupDto(
                    DiscordMemberLookupStatusEnum.Found,
                    member.IsBot
                );
            }
            catch (Exception ex)
            {
                _logger.Warning(
                    ex,
                    "Failed to determine whether member {MemberId} is a bot in guild {GuildId}.",
                    memberId,
                    guildId
                );
                return new DiscordMemberLookupDto(
                    DiscordMemberLookupStatusEnum.Unavailable,
                    false
                );
            }
        }

        public async Task<DiscordRoleDto?> GetRoleAsync(ulong roleId, ulong guildId)
        {
            _logger.Information("Fetching role with ID {RoleId} in guild {GuildId}...", roleId, guildId);

            try
            {
                DiscordGuild guild = await _discordClient.GetGuildAsync(guildId);
                DiscordRole role = await guild.GetRoleAsync(roleId);

                return DiscordRoleMapper.Map(role);
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Failed to fetch role with ID {RoleId} in guild {GuildId}.", roleId, guildId);
                throw;
            }
        }

        public async Task<bool> AssignRoleToMemberAsync(ulong guildId, ulong memberId, ulong roleId)
        {
            _logger.Information(
                "Assigning role {RoleId} to member {MemberId} in guild {GuildId}...",
                roleId,
                memberId,
                guildId
            );

            try
            {
                DiscordGuild guild = await _discordClient.GetGuildAsync(guildId);
                DiscordMember member = await guild.GetMemberAsync(memberId);
                DiscordRole role = await guild.GetRoleAsync(roleId);

                await member.GrantRoleAsync(role);

                return true;
            }
            catch (Exception ex)
            {
                _logger.Error(
                    ex,
                    "Failed to assign role {RoleId} to member {MemberId} in guild {GuildId}.",
                    roleId,
                    memberId,
                    guildId
                );
                return false;
            }
        }

        public async Task<bool> RemoveRoleFromMemberAsync(ulong guildId, ulong memberId, ulong roleId)
        {
            _logger.Information(
                "Removing role {RoleId} from member {MemberId} in guild {GuildId}...",
                roleId,
                memberId,
                guildId
            );

            try
            {
                DiscordGuild guild = await _discordClient.GetGuildAsync(guildId);
                DiscordMember member = await guild.GetMemberAsync(memberId);
                DiscordRole role = await guild.GetRoleAsync(roleId);

                await member.RevokeRoleAsync(role);

                return true;
            }
            catch (Exception ex)
            {
                _logger.Error(
                    ex,
                    "Failed to remove role {RoleId} from member {MemberId} in guild {GuildId}.",
                    roleId,
                    memberId,
                    guildId
                );
                return false;
            }
        }
    }
}
