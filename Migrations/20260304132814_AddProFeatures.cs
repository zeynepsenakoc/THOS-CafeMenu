using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CafeMenuApp.Migrations
{
    /// <inheritdoc />
    public partial class AddProFeatures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CreatorUserId",
                table: "Properties",
                type: "int",
                nullable: false,
                defaultValue:1);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Products",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_Properties_CreatorUserId",
                table: "Properties",
                column: "CreatorUserId");

            migrationBuilder.AddForeignKey(
                name: "FK_Properties_Users_CreatorUserId",
                table: "Properties",
                column: "CreatorUserId",
                principalTable: "Users",
                principalColumn: "UserId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Properties_Users_CreatorUserId",
                table: "Properties");

            migrationBuilder.DropIndex(
                name: "IX_Properties_CreatorUserId",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "CreatorUserId",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Products");
        }
    }
}
