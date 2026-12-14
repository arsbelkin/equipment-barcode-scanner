using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EquipmentScanner.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class MarkUnrecognizedScans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE "ScanRequests"
                SET "Status" = 4
                WHERE "Status" = 2 AND BTRIM("CodesJson") = '[]' AND "Error" IS NULL;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                UPDATE "ScanRequests"
                SET "Status" = 2
                WHERE "Status" = 4;
                """);
        }
    }
}
