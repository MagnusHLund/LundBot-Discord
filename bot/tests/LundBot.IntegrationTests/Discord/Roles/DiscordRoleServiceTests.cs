using DSharpPlus.Entities;
using LundBot.Application.Discord.Roles;
using LundBot.IntegrationTests.Discord.Events.Support;
using LundBot.Infrastructure.Discord.Roles;
using Xunit;

namespace LundBot.IntegrationTests.Discord.Roles;

public sealed class DiscordRoleServiceTests : DiscordEventTestBase
{
    [Fact]
    public async Task GetRole_returns_role_from_cached_guild()
    {
        DiscordEventData.AddRole(Host.Client);
        DiscordRoleService service = new DiscordRoleService(Host.Client);

        DiscordRoleDto? role = await service.GetRoleAsync(DiscordEventData.RoleId, DiscordEventData.GuildId);

        Assert.Equal(new DiscordRoleDto(DiscordEventData.RoleId, "Onboarding"), role);
    }

    [Fact]
    public async Task GetRole_reports_administrator_permission_from_current_role()
    {
        DiscordRole role = DiscordEventData.AddRole(Host.Client);
        DiscordEventData.Set(role, "Permissions", new DiscordPermissions(DiscordPermission.Administrator));
        DiscordRoleService service = new DiscordRoleService(Host.Client);

        DiscordRoleDto? result = await service.GetRoleAsync(DiscordEventData.RoleId, DiscordEventData.GuildId);

        Assert.NotNull(result);
        Assert.True(result.HasAdministratorPermission);
    }

    [Fact]
    public async Task AssignRole_and_removeRole_call_discord_role_endpoints()
    {
        DiscordEventData.AddRole(Host.Client);
        DiscordRoleService service = new DiscordRoleService(Host.Client);

        bool assigned = await service.AssignRoleToMemberAsync(
            DiscordEventData.GuildId,
            DiscordEventData.UserId,
            DiscordEventData.RoleId
        );
        bool removed = await service.RemoveRoleFromMemberAsync(
            DiscordEventData.GuildId,
            DiscordEventData.UserId,
            DiscordEventData.RoleId
        );

        Assert.True(assigned);
        Assert.True(removed);
        Assert.Contains(
            $"PUT /api/v10/guilds/{DiscordEventData.GuildId}/members/{DiscordEventData.UserId}/roles/{DiscordEventData.RoleId}",
            Host.Transport.Requests
        );
        Assert.Contains(
            $"DELETE /api/v10/guilds/{DiscordEventData.GuildId}/members/{DiscordEventData.UserId}/roles/{DiscordEventData.RoleId}",
            Host.Transport.Requests
        );
    }

    [Fact]
    public async Task AssignRole_returns_false_when_discord_rejects_the_change()
    {
        DiscordEventData.AddRole(Host.Client);
        Host.Transport.RejectRoleChanges = true;
        DiscordRoleService service = new DiscordRoleService(Host.Client);

        bool assigned = await service.AssignRoleToMemberAsync(
            DiscordEventData.GuildId,
            DiscordEventData.UserId,
            DiscordEventData.RoleId
        );

        Assert.False(assigned);
    }
}
