using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SRVIndia.Migrations
{
    /// <inheritdoc />
    public partial class AddAccessLevelAndFeatured : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Existing rights keep full (Add/Edit) access.
            migrationBuilder.AddColumn<string>(
                name: "AccessLevel",
                table: "UserPermissions",
                type: "nvarchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "Edit");

            migrationBuilder.AddColumn<bool>(
                name: "IsFeatured",
                table: "CatalogProducts",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AccessLevel",
                table: "UserPermissions");

            migrationBuilder.DropColumn(
                name: "IsFeatured",
                table: "CatalogProducts");
        }
    }
}
