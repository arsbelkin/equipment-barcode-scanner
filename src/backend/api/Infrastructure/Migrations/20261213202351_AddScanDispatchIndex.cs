using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EquipmentScanner.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddScanDispatchIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_ScanRequests_Status_CreatedTime",
                table: "ScanRequests",
                columns: new[] { "Status", "CreatedTime" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ScanRequests_Status_CreatedTime",
                table: "ScanRequests");
        }
    }
}
