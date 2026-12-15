using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EquipmentScanner.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class NormalizeScanCodes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ScanCodes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Id"),
                    ScanRequestId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Задача сканирования"),
                    Position = table.Column<int>(type: "integer", nullable: false, comment: "Порядок кода в результате"),
                    Text = table.Column<string>(type: "character varying(8192)", maxLength: 8192, nullable: false, comment: "Текст распознанного кода"),
                    Format = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false, comment: "Формат кода"),
                    EquipmentId = table.Column<Guid>(type: "uuid", nullable: true, comment: "Оборудование, если код найден в каталоге")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScanCodes", x => x.Id);
                    table.CheckConstraint("CK_ScanCodes_Position", "\"Position\" >= 0");
                    table.ForeignKey(
                        name: "FK_ScanCodes_Equipment_EquipmentId",
                        column: x => x.EquipmentId,
                        principalTable: "Equipment",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_ScanCodes_ScanRequests_ScanRequestId",
                        column: x => x.ScanRequestId,
                        principalTable: "ScanRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                },
                comment: "Распознанные коды оборудования");

            migrationBuilder.CreateIndex(
                name: "IX_ScanCodes_EquipmentId",
                table: "ScanCodes",
                column: "EquipmentId");

            migrationBuilder.CreateIndex(
                name: "IX_ScanCodes_ScanRequestId_Position",
                table: "ScanCodes",
                columns: new[] { "ScanRequestId", "Position" },
                unique: true);

            // Copy every existing code, preserving its order, before removing the JSON column.
            migrationBuilder.Sql("""
                INSERT INTO "ScanCodes" ("Id", "ScanRequestId", "Position", "Text", "Format", "EquipmentId")
                SELECT gen_random_uuid(), scan."Id", (code.ordinality - 1)::integer,
                       code.value ->> 'text', code.value ->> 'format', equipment."Id"
                FROM "ScanRequests" AS scan
                CROSS JOIN LATERAL json_array_elements(scan."CodesJson"::json)
                    WITH ORDINALITY AS code(value, ordinality)
                LEFT JOIN "Equipment" AS equipment ON equipment."Code" = code.value ->> 'text';
                """);

            migrationBuilder.DropColumn(
                name: "CodesJson",
                table: "ScanRequests");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CodesJson",
                table: "ScanRequests",
                type: "text",
                nullable: false,
                defaultValue: "[]",
                comment: "Распознанные коды в JSON");

            migrationBuilder.Sql("""
                UPDATE "ScanRequests" AS scan
                SET "CodesJson" = (
                    SELECT COALESCE(json_agg(json_build_object('text', code."Text", 'format', code."Format")
                                            ORDER BY code."Position"), '[]'::json)::text
                    FROM "ScanCodes" AS code
                    WHERE code."ScanRequestId" = scan."Id"
                );
                """);

            migrationBuilder.DropTable(
                name: "ScanCodes");
        }
    }
}
