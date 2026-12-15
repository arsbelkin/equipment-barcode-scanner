using System.Text.Json;
using EquipmentScanner.Application.TransferModels.EquipmentType;
using EquipmentScanner.Application.TransferModels.ProductionObject;

namespace EquipmentScanner.Application.TransferModels.Equipment;

public class EquipmentInfoDTO
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public EquipmentTypeInfoDTO EquipmentType { get; set; } = null!;
    public ProductionObjectInfoDTO ProductionObject { get; set; } = null!;
    public string? Manufacturer { get; set; }
    public string? Model { get; set; }
    public string? SerialNumber { get; set; }
    public string? Location { get; set; }
    public string? Description { get; set; }
    public JsonElement Parameters { get; set; }
}
