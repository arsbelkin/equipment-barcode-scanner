using System.Text.Json;
using EquipmentScanner.Application.TransferModels.Equipment;
using EquipmentScanner.Application.TransferModels.EquipmentType;
using EquipmentScanner.Application.TransferModels.ProductionObject;
using EquipmentScanner.Domain.Models;

namespace EquipmentScanner.Application.Services;

internal static class CatalogDtoMapper
{
    public static EquipmentInfoDTO ToDto(Equipment equipment)
    {
        using var parameters = JsonDocument.Parse(equipment.Parameters);
        return new EquipmentInfoDTO
        {
            Id = equipment.Id,
            Code = equipment.Code,
            Name = equipment.Name,
            EquipmentType = ToDto(equipment.EquipmentType),
            ProductionObject = ToDto(equipment.ProductionObject),
            Manufacturer = equipment.Manufacturer,
            Model = equipment.Model,
            SerialNumber = equipment.SerialNumber,
            Location = equipment.Location,
            Description = equipment.Description,
            Parameters = parameters.RootElement.Clone()
        };
    }

    public static EquipmentTypeInfoDTO ToDto(EquipmentType equipmentType)
    {
        return new EquipmentTypeInfoDTO { Id = equipmentType.Id, Code = equipmentType.Code, Name = equipmentType.Name };
    }

    public static ProductionObjectInfoDTO ToDto(ProductionObject productionObject)
    {
        return new ProductionObjectInfoDTO
        {
            Id = productionObject.Id,
            Code = productionObject.Code,
            Name = productionObject.Name,
            Type = productionObject.Type,
            Location = productionObject.Location,
            Description = productionObject.Description
        };
    }
}
