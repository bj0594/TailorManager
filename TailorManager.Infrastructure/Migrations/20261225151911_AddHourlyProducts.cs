using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TailorManager.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddHourlyProducts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Products",
                columns: new[] { "Id", "Kind", "Name", "OrderTypes", "Price" },
                values: new object[,]
                {
                    { new Guid("a1000000-0000-0000-0000-000000000009"), 2, "Tailoring work, per hour", new int[0], 800m },
                    { new Guid("a1000000-0000-0000-0000-000000000010"), 2, "Embroidery, per hour", new int[0], 950m }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: new Guid("a1000000-0000-0000-0000-000000000009"));

            migrationBuilder.DeleteData(
                table: "Products",
                keyColumn: "Id",
                keyValue: new Guid("a1000000-0000-0000-0000-000000000010"));
        }
    }
}
