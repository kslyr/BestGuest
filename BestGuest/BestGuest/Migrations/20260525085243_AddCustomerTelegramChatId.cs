using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BestGuest.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomerTelegramChatId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "CustomerTelegramChatId",
                table: "Orders",
                type: "INTEGER",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CustomerTelegramChatId",
                table: "Orders");
        }
    }
}
