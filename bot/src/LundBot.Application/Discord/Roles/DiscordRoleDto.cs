namespace LundBot.Application.Discord.Roles
{
    public sealed record DiscordRoleDto
    {
        public ulong RoleId { get; }
        public string Name { get; }
        public bool HasAdministratorPermission { get; }

        public DiscordRoleDto(ulong roleId, string name, bool hasAdministratorPermission = false)
        {
            RoleId = roleId;
            Name = name;
            HasAdministratorPermission = hasAdministratorPermission;
        }
    }
}
