using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace EquipmentScanner.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddOilfieldEquipmentCatalog : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EquipmentTypes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Id"),
                    Code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, comment: "Код типа"),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, comment: "Название типа")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EquipmentTypes", x => x.Id);
                },
                comment: "Типы оборудования");

            migrationBuilder.CreateTable(
                name: "ProductionObjects",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Id"),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, comment: "Код объекта"),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false, comment: "Название объекта"),
                    Type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false, comment: "Тип объекта"),
                    Location = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: false, comment: "Местоположение"),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true, comment: "Описание")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionObjects", x => x.Id);
                },
                comment: "Объекты добычи нефти");

            migrationBuilder.CreateTable(
                name: "Equipment",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false, comment: "Id"),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, comment: "Код на маркировке оборудования"),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false, comment: "Название оборудования"),
                    EquipmentTypeId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Тип оборудования"),
                    ProductionObjectId = table.Column<Guid>(type: "uuid", nullable: false, comment: "Объект добычи нефти"),
                    Manufacturer = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, comment: "Изготовитель"),
                    Model = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, comment: "Модель"),
                    SerialNumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true, comment: "Заводской номер"),
                    Location = table.Column<string>(type: "character varying(250)", maxLength: 250, nullable: true, comment: "Место установки на объекте"),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true, comment: "Описание"),
                    Parameters = table.Column<string>(type: "jsonb", nullable: false, defaultValueSql: "'{}'::jsonb", comment: "Технические характеристики в JSON")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Equipment", x => x.Id);
                    table.CheckConstraint("CK_Equipment_Parameters_Object", "jsonb_typeof(\"Parameters\") = 'object'");
                    table.ForeignKey(
                        name: "FK_Equipment_EquipmentTypes_EquipmentTypeId",
                        column: x => x.EquipmentTypeId,
                        principalTable: "EquipmentTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Equipment_ProductionObjects_ProductionObjectId",
                        column: x => x.ProductionObjectId,
                        principalTable: "ProductionObjects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                },
                comment: "Оборудование объектов добычи нефти");

            migrationBuilder.InsertData(
                table: "EquipmentTypes",
                columns: new[] { "Id", "Code", "Name" },
                values: new object[,]
                {
                    { new Guid("10000000-0000-0000-0000-000000000001"), "Pump", "Насос" },
                    { new Guid("10000000-0000-0000-0000-000000000002"), "Motor", "Электродвигатель" },
                    { new Guid("10000000-0000-0000-0000-000000000003"), "PressureSensor", "Датчик давления" },
                    { new Guid("10000000-0000-0000-0000-000000000004"), "Tank", "Ёмкость" }
                });

            migrationBuilder.InsertData(
                table: "ProductionObjects",
                columns: new[] { "Id", "Code", "Description", "Location", "Name", "Type" },
                values: new object[,]
                {
                    { new Guid("20000000-0000-0000-0000-000000000001"), "OP-001", "Учебный объект добычи нефти со скважиной №101.", "Учебное месторождение, северный участок", "Кустовая площадка №1", "WellPad" },
                    { new Guid("20000000-0000-0000-0000-000000000002"), "OP-002", "Учебный объект добычи нефти со скважиной №201.", "Учебное месторождение, восточный участок", "Кустовая площадка №2", "WellPad" },
                    { new Guid("20000000-0000-0000-0000-000000000003"), "OP-003", "Учебная станция сбора и перекачки добываемой жидкости.", "Учебное месторождение, центральный участок", "Дожимная насосная станция №1", "BoosterPumpStation" }
                });

            migrationBuilder.InsertData(
                table: "Equipment",
                columns: new[] { "Id", "Code", "Description", "EquipmentTypeId", "Location", "Manufacturer", "Model", "Name", "Parameters", "ProductionObjectId", "SerialNumber" },
                values: new object[,]
                {
                    { new Guid("30000000-0000-0000-0000-000000000001"), "EQ-0001", "Учебная запись. Все технические характеристики условные.", new Guid("10000000-0000-0000-0000-000000000001"), "Скважина №101", "Учебный изготовитель", "DEMO-ESP-01", "Электроцентробежный насос скважины №101", "{\"flowM3PerHour\":2.5,\"headMeters\":1200}", new Guid("20000000-0000-0000-0000-000000000001"), "DEMO-0001" },
                    { new Guid("30000000-0000-0000-0000-000000000002"), "EQ-0002", "Учебная запись. Все технические характеристики условные.", new Guid("10000000-0000-0000-0000-000000000002"), "Скважина №101", "Учебный изготовитель", "DEMO-MOTOR-01", "Погружной электродвигатель скважины №101", "{\"powerKw\":45,\"rpm\":3000}", new Guid("20000000-0000-0000-0000-000000000001"), "DEMO-0002" },
                    { new Guid("30000000-0000-0000-0000-000000000003"), "EQ-0003", "Учебная запись. Все технические характеристики условные.", new Guid("10000000-0000-0000-0000-000000000003"), "Устье скважины №101", "Учебный изготовитель", "DEMO-PRESSURE-01", "Датчик давления скважины №101", "{\"minPressureMPa\":0,\"maxPressureMPa\":25}", new Guid("20000000-0000-0000-0000-000000000001"), "DEMO-0003" },
                    { new Guid("30000000-0000-0000-0000-000000000004"), "EQ-0004", "Учебная запись. Все технические характеристики условные.", new Guid("10000000-0000-0000-0000-000000000001"), "Скважина №201", "Учебный изготовитель", "DEMO-ESP-02", "Электроцентробежный насос скважины №201", "{\"flowM3PerHour\":3.75,\"headMeters\":1400}", new Guid("20000000-0000-0000-0000-000000000002"), "DEMO-0004" },
                    { new Guid("30000000-0000-0000-0000-000000000005"), "EQ-0005", "Учебная запись. Все технические характеристики условные.", new Guid("10000000-0000-0000-0000-000000000002"), "Скважина №201", "Учебный изготовитель", "DEMO-MOTOR-02", "Погружной электродвигатель скважины №201", "{\"powerKw\":55,\"rpm\":3000}", new Guid("20000000-0000-0000-0000-000000000002"), "DEMO-0005" },
                    { new Guid("30000000-0000-0000-0000-000000000006"), "EQ-0006", "Учебная запись. Все технические характеристики условные.", new Guid("10000000-0000-0000-0000-000000000001"), "Насосный зал ДНС №1", "Учебный изготовитель", "DEMO-TRANSFER-01", "Насос перекачки добываемой жидкости №1", "{\"flowM3PerHour\":25,\"headMeters\":30}", new Guid("20000000-0000-0000-0000-000000000003"), "DEMO-0006" },
                    { new Guid("30000000-0000-0000-0000-000000000007"), "EQ-0007", "Учебная запись. Все технические характеристики условные.", new Guid("10000000-0000-0000-0000-000000000003"), "Напорный трубопровод ДНС №1", "Учебный изготовитель", "DEMO-PRESSURE-02", "Датчик давления на выходе ДНС №1", "{\"minPressureMPa\":0,\"maxPressureMPa\":6}", new Guid("20000000-0000-0000-0000-000000000003"), "DEMO-0007" },
                    { new Guid("30000000-0000-0000-0000-000000000008"), "EQ-0008", "Учебная запись. Все технические характеристики условные.", new Guid("10000000-0000-0000-0000-000000000004"), "Площадка ёмкостей ДНС №1", "Учебный изготовитель", "DEMO-TANK-01", "Буферная ёмкость добываемой жидкости №1", "{\"volumeM3\":50}", new Guid("20000000-0000-0000-0000-000000000003"), "DEMO-0008" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Equipment_Code",
                table: "Equipment",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Equipment_EquipmentTypeId",
                table: "Equipment",
                column: "EquipmentTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_Equipment_ProductionObjectId",
                table: "Equipment",
                column: "ProductionObjectId");

            migrationBuilder.CreateIndex(
                name: "IX_EquipmentTypes_Code",
                table: "EquipmentTypes",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionObjects_Code",
                table: "ProductionObjects",
                column: "Code",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Equipment");

            migrationBuilder.DropTable(
                name: "EquipmentTypes");

            migrationBuilder.DropTable(
                name: "ProductionObjects");
        }
    }
}
