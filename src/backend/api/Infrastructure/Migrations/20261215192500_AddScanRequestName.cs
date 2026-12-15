using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EquipmentScanner.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddScanRequestName : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "ScanRequests",
                type: "character varying(255)",
                maxLength: 255,
                nullable: true,
                comment: "Название задачи сканирования");

            migrationBuilder.Sql("""
                UPDATE "ScanRequests" SET "Name" = "OriginalFileName";
                """);

            migrationBuilder.AlterColumn<string>(
                name: "Name",
                table: "ScanRequests",
                type: "character varying(255)",
                maxLength: 255,
                nullable: false,
                comment: "Название задачи сканирования",
                oldClrType: typeof(string),
                oldType: "character varying(255)",
                oldMaxLength: 255,
                oldNullable: true,
                oldComment: "Название задачи сканирования");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Name",
                table: "ScanRequests");
        }
    }
}
