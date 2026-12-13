using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JavaMaster.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddDeckLifetimeRewards : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "BestAchievedAt",
                table: "UserDeckProgress",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PaidCoins",
                table: "UserDeckProgress",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "PaidXp",
                table: "UserDeckProgress",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // Existing progress rows were created by the old one-time 120/30
            // payout. Mark that as already paid so a replay cannot pay twice.
            migrationBuilder.Sql("""
                UPDATE [UserDeckProgress]
                SET [PaidXp] = 120,
                    [PaidCoins] = 30,
                    [BestAchievedAt] = COALESCE([BestAchievedAt], [LastPlayedAt]);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BestAchievedAt",
                table: "UserDeckProgress");

            migrationBuilder.DropColumn(
                name: "PaidCoins",
                table: "UserDeckProgress");

            migrationBuilder.DropColumn(
                name: "PaidXp",
                table: "UserDeckProgress");
        }
    }
}
