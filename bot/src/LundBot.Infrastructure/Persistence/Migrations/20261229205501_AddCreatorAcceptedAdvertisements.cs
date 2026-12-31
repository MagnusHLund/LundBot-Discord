using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LundBot.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261229205501_AddCreatorAcceptedAdvertisements : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "AcceptedAdvertisementMessageId",
            table: "CreatorProfiles");

        migrationBuilder.CreateTable(
            name: "CreatorAcceptedAdvertisements",
            columns: table => new
            {
                CreatorAcceptedAdvertisementId = table.Column<uint>(type: "int unsigned", nullable: false)
                    .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                CreatorProfileId = table.Column<uint>(type: "int unsigned", nullable: false),
                DiscordMessageId = table.Column<ulong>(type: "bigint unsigned", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime(3)", nullable: false, defaultValueSql: "UTC_TIMESTAMP(3)")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CreatorAcceptedAdvertisements", x => x.CreatorAcceptedAdvertisementId);
                table.ForeignKey(
                    name: "FK_CreatorAcceptedAdvertisements_CreatorProfiles_CreatorProfile~",
                    column: x => x.CreatorProfileId,
                    principalTable: "CreatorProfiles",
                    principalColumn: "CreatorProfileId",
                    onDelete: ReferentialAction.Cascade);
            })
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.CreateIndex(
            name: "CreatorAcceptedAdvertisements_index_1",
            table: "CreatorAcceptedAdvertisements",
            columns: new[] { "CreatorProfileId", "DiscordMessageId" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "CreatorAcceptedAdvertisements");

        migrationBuilder.AddColumn<ulong>(
            name: "AcceptedAdvertisementMessageId",
            table: "CreatorProfiles",
            type: "bigint unsigned",
            nullable: true);
    }
}
