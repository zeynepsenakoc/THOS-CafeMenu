using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CafeMenuApp.Migrations
{
    /// <inheritdoc />
    public partial class AddCafeTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Önce Cafes tablosunu oluştur
            migrationBuilder.CreateTable(
                name: "Cafes",
                columns: table => new
                {
                    CafeId = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CafeName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    LogoPath = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedDate = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Cafes", x => x.CafeId);
                });

            // 2. Default cafe ekle
            migrationBuilder.Sql("SET IDENTITY_INSERT Cafes ON; INSERT INTO Cafes (CafeId, CafeName, Description, IsActive, CreatedDate) VALUES (1, 'Demo Cafe', 'Varsayilan cafe', 1, GETDATE()); SET IDENTITY_INSERT Cafes OFF;");

            // 3. Users'a kolonları ekle
            migrationBuilder.AddColumn<int>(
                name: "CafeId",
                table: "Users",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<bool>(
                name: "IsOwner",
                table: "Users",
                type: "bit",
                nullable: false,
                defaultValue: true);

            // 4. Mevcut users'ı güncelle
            migrationBuilder.Sql("UPDATE Users SET CafeId = 1, IsOwner = 1;");

            // 5. Index ve FK ekle
            migrationBuilder.CreateIndex(
                name: "IX_Users_CafeId",
                table: "Users",
                column: "CafeId");

            migrationBuilder.AddForeignKey(
                name: "FK_Users_Cafes_CafeId",
                table: "Users",
                column: "CafeId",
                principalTable: "Cafes",
                principalColumn: "CafeId",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Users_Cafes_CafeId",
                table: "Users");

            migrationBuilder.DropTable(
                name: "Cafes");

            migrationBuilder.DropIndex(
                name: "IX_Users_CafeId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "CafeId",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "IsOwner",
                table: "Users");
        }
    }
}
