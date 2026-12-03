using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TailorManager.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddHistoryStatuses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "FromStatus",
                table: "OrderHistoryEntry",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ToStatus",
                table: "OrderHistoryEntry",
                type: "integer",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FromStatus",
                table: "OrderHistoryEntry");

            migrationBuilder.DropColumn(
                name: "ToStatus",
                table: "OrderHistoryEntry");
        }
    }
}
