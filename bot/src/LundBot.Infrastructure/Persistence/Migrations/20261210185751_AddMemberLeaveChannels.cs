using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace LundBot.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class AddMemberLeaveChannels : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "MemberLeaveChannels",
            columns: table => new
            {
                MemberLeaveChannelId = table.Column<uint>(type: "int unsigned", nullable: false)
                    .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                ChannelId = table.Column<ulong>(type: "bigint unsigned", nullable: false),
                GuildId = table.Column<ulong>(type: "bigint unsigned", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime(3)", nullable: false, defaultValueSql: "UTC_TIMESTAMP(3)")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MemberLeaveChannels", x => x.MemberLeaveChannelId);
            })
            .Annotation("MySql:CharSet", "utf8mb4");

        migrationBuilder.CreateIndex(
            name: "MemberLeaveChannels_index_1",
            table: "MemberLeaveChannels",
            column: "ChannelId");

        migrationBuilder.CreateIndex(
            name: "MemberLeaveChannels_index_2",
            table: "MemberLeaveChannels",
            column: "GuildId",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "MemberLeaveChannels");
    }
}
