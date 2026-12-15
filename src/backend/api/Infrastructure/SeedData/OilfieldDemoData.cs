using EquipmentScanner.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace EquipmentScanner.Infrastructure.SeedData;

public static class OilfieldDemoData
{
    public static void Seed(ModelBuilder modelBuilder)
    {
        var pumpId = new Guid("10000000-0000-0000-0000-000000000001");
        var motorId = new Guid("10000000-0000-0000-0000-000000000002");
        var sensorId = new Guid("10000000-0000-0000-0000-000000000003");
        var tankId = new Guid("10000000-0000-0000-0000-000000000004");
        var firstPadId = new Guid("20000000-0000-0000-0000-000000000001");
        var secondPadId = new Guid("20000000-0000-0000-0000-000000000002");
        var stationId = new Guid("20000000-0000-0000-0000-000000000003");

        modelBuilder.Entity<EquipmentType>().HasData(
            new EquipmentType { Id = pumpId, Code = "Pump", Name = "Насос" },
            new EquipmentType { Id = motorId, Code = "Motor", Name = "Электродвигатель" },
            new EquipmentType { Id = sensorId, Code = "PressureSensor", Name = "Датчик давления" },
            new EquipmentType { Id = tankId, Code = "Tank", Name = "Ёмкость" });

        modelBuilder.Entity<ProductionObject>().HasData(
            new ProductionObject
            {
                Id = firstPadId, Code = "OP-001", Name = "Кустовая площадка №1", Type = "WellPad",
                Location = "Учебное месторождение, северный участок",
                Description = "Учебный объект добычи нефти со скважиной №101."
            },
            new ProductionObject
            {
                Id = secondPadId, Code = "OP-002", Name = "Кустовая площадка №2", Type = "WellPad",
                Location = "Учебное месторождение, восточный участок",
                Description = "Учебный объект добычи нефти со скважиной №201."
            },
            new ProductionObject
            {
                Id = stationId, Code = "OP-003", Name = "Дожимная насосная станция №1", Type = "BoosterPumpStation",
                Location = "Учебное месторождение, центральный участок",
                Description = "Учебная станция сбора и перекачки добываемой жидкости."
            });

        modelBuilder.Entity<Equipment>().HasData(
            CreateEquipment(1, "Электроцентробежный насос скважины №101", pumpId, firstPadId,
                "Скважина №101", "DEMO-ESP-01", """{"flowM3PerHour":2.5,"headMeters":1200}"""),
            CreateEquipment(2, "Погружной электродвигатель скважины №101", motorId, firstPadId,
                "Скважина №101", "DEMO-MOTOR-01", """{"powerKw":45,"rpm":3000}"""),
            CreateEquipment(3, "Датчик давления скважины №101", sensorId, firstPadId,
                "Устье скважины №101", "DEMO-PRESSURE-01", """{"minPressureMPa":0,"maxPressureMPa":25}"""),
            CreateEquipment(4, "Электроцентробежный насос скважины №201", pumpId, secondPadId,
                "Скважина №201", "DEMO-ESP-02", """{"flowM3PerHour":3.75,"headMeters":1400}"""),
            CreateEquipment(5, "Погружной электродвигатель скважины №201", motorId, secondPadId,
                "Скважина №201", "DEMO-MOTOR-02", """{"powerKw":55,"rpm":3000}"""),
            CreateEquipment(6, "Насос перекачки добываемой жидкости №1", pumpId, stationId,
                "Насосный зал ДНС №1", "DEMO-TRANSFER-01", """{"flowM3PerHour":25,"headMeters":30}"""),
            CreateEquipment(7, "Датчик давления на выходе ДНС №1", sensorId, stationId,
                "Напорный трубопровод ДНС №1", "DEMO-PRESSURE-02", """{"minPressureMPa":0,"maxPressureMPa":6}"""),
            CreateEquipment(8, "Буферная ёмкость добываемой жидкости №1", tankId, stationId,
                "Площадка ёмкостей ДНС №1", "DEMO-TANK-01", """{"volumeM3":50}"""));
    }

    private static Equipment CreateEquipment(int number, string name, Guid typeId, Guid objectId,
        string location, string model, string parameters)
    {
        return new Equipment
        {
            Id = new Guid($"30000000-0000-0000-0000-{number:D12}"),
            Code = $"EQ-{number:D4}", Name = name, EquipmentTypeId = typeId, ProductionObjectId = objectId,
            Manufacturer = "Учебный изготовитель", Model = model, SerialNumber = $"DEMO-{number:D4}",
            Location = location, Description = "Учебная запись. Все технические характеристики условные.",
            Parameters = parameters
        };
    }
}
