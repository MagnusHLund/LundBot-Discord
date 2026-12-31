namespace LundBot.Application.Discord.Roles
{
    public interface IDiscordRoleService
    {
        Task<IReadOnlyList<DiscordRoleDto>?> GetAllRolesForMemberAsync(ulong memberId, ulong guildId);
        Task<DiscordRoleDto?> GetRoleAsync(ulong roleId, ulong guildId);
        Task<bool> DoesMemberHaveRoleAsync(ulong memberId, ulong guildId, ulong roleId);
        Task<bool> IsMemberAdministratorAsync(ulong memberId, ulong guildId);
        Task<bool> IsMemberOwnerAsync(ulong memberId, ulong guildId);
        Task<DiscordMemberLookupDto> IsMemberABotAsync(ulong memberId, ulong guildId);
        Task<bool> AssignRoleToMemberAsync(ulong guildId, ulong memberId, ulong roleId);
        Task<bool> RemoveRoleFromMemberAsync(ulong guildId, ulong memberId, ulong roleId);
    }
}
