using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace TailorManager.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddProducts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Products",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Kind = table.Column<int>(type: "integer", nullable: false),
                    Price = table.Column<decimal>(type: "numeric", nullable: false),
                    OrderTypes = table.Column<int[]>(type: "integer[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Products", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "Products",
                columns: new[] { "Id", "Kind", "Name", "OrderTypes", "Price" },
                values: new object[,]
                {
                    { new Guid("a1000000-0000-0000-0000-000000000001"), 1, "Shorten trousers", new[] { 1, 2 }, 450m },
                    { new Guid("a1000000-0000-0000-0000-000000000002"), 1, "Take in the waist", new[] { 1, 2 }, 300m },
                    { new Guid("a1000000-0000-0000-0000-000000000003"), 1, "Replace zipper", new[] { 1, 2 }, 350m },
                    { new Guid("a1000000-0000-0000-0000-000000000004"), 1, "Cleaning and pressing", new[] { 1, 2 }, 400m },
                    { new Guid("a1000000-0000-0000-0000-000000000005"), 1, "Sew on silver buttons", new[] { 0, 1, 2 }, 250m },
                    { new Guid("a1000000-0000-0000-0000-000000000006"), 0, "Bunad shirt, made to measure", new[] { 0 }, 2400m },
                    { new Guid("a1000000-0000-0000-0000-000000000007"), 0, "Bunad apron", new[] { 0 }, 1800m },
                    { new Guid("a1000000-0000-0000-0000-000000000008"), 0, "Silver button", new[] { 0, 1 }, 120m }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Products");
        }
    }
}
