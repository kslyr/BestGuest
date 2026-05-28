using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BestGuest.Migrations
{
    /// <inheritdoc />
    public partial class UseTelegramUsername : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CustomerTelegramChatId",
                table: "Orders");

            migrationBuilder.AddColumn<string>(
                name: "CustomerTelegramUsername",
                table: "Orders",
                type: "TEXT",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "TelegramClientLinks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Username = table.Column<string>(type: "TEXT", nullable: false),
                    ChatId = table.Column<long>(type: "INTEGER", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TelegramClientLinks", x => x.Id);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "TelegramClientLinks");

            migrationBuilder.DropColumn(
                name: "CustomerTelegramUsername",
                table: "Orders");

            migrationBuilder.AddColumn<long>(
                name: "CustomerTelegramChatId",
                table: "Orders",
                type: "INTEGER",
                nullable: true);
        }
    }
}
