using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LundBot.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261229184611_AddAcceptedAdvertisementMessageId : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<ulong>(
            name: "AcceptedAdvertisementMessageId",
            table: "CreatorProfiles",
            type: "bigint unsigned",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "AcceptedAdvertisementMessageId",
            table: "CreatorProfiles");
    }
}
