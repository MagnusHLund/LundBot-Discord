using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LundBot.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class AddCreatorAdvertising : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "CreatorProfiles",
            columns: table => new
            {
                CreatorProfileId = table.Column<uint>(type: "int unsigned", nullable: false)
                    .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                GuildId = table.Column<ulong>(type: "bigint unsigned", nullable: false),
                DiscordUserId = table.Column<ulong>(type: "bigint unsigned", nullable: false),
                LastAdvertisedAtUtc = table.Column<DateTime>(type: "datetime(3)", nullable: true),
                InviteCode = table.Column<string>(type: "varchar(64)", nullable: false, collation: "utf8mb4_bin")
                    .Annotation("MySql:CharSet", "utf8mb4"),
                CreatedAt = table.Column<DateTime>(type: "datetime(3)", nullable: false, defaultValueSql: "UTC_TIMESTAMP(3)"),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CreatorProfiles", x => x.CreatorProfileId);
            }
        )
        .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.CreateTable(
            name: "CreatorGuildSettings",
            columns: table => new
            {
                CreatorGuildSettingsId = table.Column<uint>(type: "int unsigned", nullable: false)
                    .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                GuildId = table.Column<ulong>(type: "bigint unsigned", nullable: false),
                AdvertisingChannelId = table.Column<ulong>(type: "bigint unsigned", nullable: true),
                CreatorRoleId = table.Column<ulong>(type: "bigint unsigned", nullable: true),
                CooldownMinutes = table.Column<int>(type: "int", nullable: false, defaultValue: 1200),
                CreatedAt = table.Column<DateTime>(type: "datetime(3)", nullable: false, defaultValueSql: "UTC_TIMESTAMP(3)"),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CreatorGuildSettings", x => x.CreatorGuildSettingsId);
            }
        )
        .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.CreateTable(
            name: "CreatorAccounts",
            columns: table => new
            {
                CreatorAccountId = table.Column<uint>(type: "int unsigned", nullable: false)
                    .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                CreatorProfileId = table.Column<uint>(type: "int unsigned", nullable: false),
                GuildId = table.Column<ulong>(type: "bigint unsigned", nullable: false),
                Platform = table.Column<string>(type: "varchar(16)", nullable: false)
                    .Annotation("MySql:CharSet", "utf8mb4"),
                ProviderAccountId = table.Column<string>(type: "varchar(128)", nullable: false, collation: "utf8mb4_bin")
                    .Annotation("MySql:CharSet", "utf8mb4"),
                DisplayName = table.Column<string>(type: "varchar(128)", nullable: false)
                    .Annotation("MySql:CharSet", "utf8mb4"),
                AccountUrl = table.Column<string>(type: "varchar(512)", nullable: false)
                    .Annotation("MySql:CharSet", "utf8mb4"),
                CreatedAt = table.Column<DateTime>(type: "datetime(3)", nullable: false, defaultValueSql: "UTC_TIMESTAMP(3)"),
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CreatorAccounts", x => x.CreatorAccountId);
                table.ForeignKey(
                    name: "fk_creator_accounts_profiles",
                    column: x => x.CreatorProfileId,
                    principalTable: "CreatorProfiles",
                    principalColumn: "CreatorProfileId",
                    onDelete: ReferentialAction.Cascade
                );
            }
        )
        .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.CreateIndex(
            name: "CreatorProfiles_index_1",
            table: "CreatorProfiles",
            columns: new[] { "GuildId", "DiscordUserId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "CreatorProfiles_index_2",
            table: "CreatorProfiles",
            column: "InviteCode",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "CreatorAccounts_index_1",
            table: "CreatorAccounts",
            columns: new[] { "CreatorProfileId", "Platform" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "CreatorAccounts_index_2",
            table: "CreatorAccounts",
            columns: new[] { "GuildId", "Platform", "ProviderAccountId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "CreatorGuildSettings_index_1",
            table: "CreatorGuildSettings",
            column: "GuildId",
            unique: true);

    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "CreatorAccounts");
        migrationBuilder.DropTable(name: "CreatorGuildSettings");
        migrationBuilder.DropTable(name: "CreatorProfiles");
    }
}
