using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EquipmentScanner.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Users",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Id"),
                    Email = table.Column<string>(type: "text", nullable: false, comment: "email"),
                    PasswordHash = table.Column<string>(type: "text", nullable: false, comment: "хэшированный пароль"),
                    CreatedTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "время создания"),
                    IsAdmin = table.Column<bool>(type: "boolean", nullable: false, comment: "является ли пользователь админом")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Users", x => x.Id);
                },
                comment: "Пользователи");

            migrationBuilder.CreateIndex(
                name: "IX_Users_Email",
                table: "Users",
                column: "Email",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Users");
        }
    }
}
