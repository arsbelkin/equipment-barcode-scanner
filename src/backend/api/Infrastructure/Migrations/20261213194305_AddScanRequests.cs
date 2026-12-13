using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EquipmentScanner.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddScanRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ScanRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Id"),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Пользователь, загрузивший фотографию"),
                    OriginalFileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false, comment: "Исходное имя фотографии"),
                    StoredFileName = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false, comment: "Имя файла в хранилище"),
                    ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, comment: "Формат фотографии"),
                    Size = table.Column<long>(type: "bigint", nullable: false, comment: "Размер файла в байтах"),
                    CreatedTime = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, comment: "Время загрузки"),
                    Status = table.Column<int>(type: "integer", nullable: false, comment: "Статус сканирования")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScanRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ScanRequests_Users_UserId",
                        column: x => x.UserId,
                        principalTable: "Users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                },
                comment: "Фотографии для сканирования");

            migrationBuilder.CreateIndex(
                name: "IX_ScanRequests_StoredFileName",
                table: "ScanRequests",
                column: "StoredFileName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ScanRequests_UserId",
                table: "ScanRequests",
                column: "UserId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ScanRequests");
        }
    }
}
