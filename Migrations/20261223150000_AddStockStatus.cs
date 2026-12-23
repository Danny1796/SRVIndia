using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SRVIndia.Migrations
{
    /// <inheritdoc />
    public partial class AddStockStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Existing admin products start as "Available".
            migrationBuilder.AddColumn<string>(
                name: "StockStatus",
                table: "CatalogProducts",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "InStock");

            // Built-in product pages: a row only exists once a status has been changed from the default.
            migrationBuilder.CreateTable(
                name: "ProductAvailabilities",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PageKey = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    StockStatus = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductAvailabilities", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProductAvailabilities_PageKey",
                table: "ProductAvailabilities",
                column: "PageKey",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProductAvailabilities");

            migrationBuilder.DropColumn(
                name: "StockStatus",
                table: "CatalogProducts");
        }
    }
}
