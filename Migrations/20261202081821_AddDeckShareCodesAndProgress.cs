using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JavaMaster.Api.Migrations
{
    /// <inheritdoc />
    public partial class AddDeckShareCodesAndProgress : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ShareCode",
                table: "Decks",
                type: "nvarchar(6)",
                maxLength: 6,
                nullable: false,
                defaultValue: "");

            // Give decks that existed before this migration a code. NEWID() is
            // different for every row, so the codes do not all match.
            migrationBuilder.Sql(@"
                UPDATE [Decks]
                SET [ShareCode] = UPPER(SUBSTRING(REPLACE(CONVERT(varchar(36), NEWID()), '-', ''), 1, 6))
                WHERE [ShareCode] = '';
            ");

            migrationBuilder.CreateTable(
                name: "UserDeckProgress",
                columns: table => new
                {
                    UserId = table.Column<int>(type: "int", nullable: false),
                    DeckId = table.Column<int>(type: "int", nullable: false),
                    TimesCompleted = table.Column<int>(type: "int", nullable: false),
                    BestAccuracy = table.Column<int>(type: "int", nullable: false),
                    LastPlayedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserDeckProgress", x => new { x.UserId, x.DeckId });
                    table.ForeignKey(
                        name: "FK_UserDeckProgress_Decks_DeckId",
                        column: x => x.DeckId,
                        principalTable: "Decks",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UserDeckProgress_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id");
                });

            migrationBuilder.CreateIndex(
                name: "IX_Decks_ShareCode",
                table: "Decks",
                column: "ShareCode",
                unique: true,
                filter: "[ShareCode] <> ''");

            migrationBuilder.CreateIndex(
                name: "IX_UserDeckProgress_DeckId",
                table: "UserDeckProgress",
                column: "DeckId");

            migrationBuilder.CreateIndex(
                name: "IX_UserDeckProgress_UserId_LastPlayedAt",
                table: "UserDeckProgress",
                columns: new[] { "UserId", "LastPlayedAt" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UserDeckProgress");

            migrationBuilder.DropIndex(
                name: "IX_Decks_ShareCode",
                table: "Decks");

            migrationBuilder.DropColumn(
                name: "ShareCode",
                table: "Decks");
        }
    }
}
