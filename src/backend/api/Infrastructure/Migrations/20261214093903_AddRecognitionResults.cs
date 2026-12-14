using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EquipmentScanner.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddRecognitionResults : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CodesJson",
                table: "ScanRequests",
                type: "text",
                nullable: false,
                defaultValue: "[]",
                comment: "Распознанные коды в JSON");

            migrationBuilder.AddColumn<DateTime>(
                name: "CompletedTime",
                table: "ScanRequests",
                type: "timestamp with time zone",
                nullable: true,
                comment: "Время завершения распознавания");

            migrationBuilder.AddColumn<string>(
                name: "Error",
                table: "ScanRequests",
                type: "character varying(500)",
                maxLength: 500,
                nullable: true,
                comment: "Ошибка распознавания");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CodesJson",
                table: "ScanRequests");

            migrationBuilder.DropColumn(
                name: "CompletedTime",
                table: "ScanRequests");

            migrationBuilder.DropColumn(
                name: "Error",
                table: "ScanRequests");
        }
    }
}
