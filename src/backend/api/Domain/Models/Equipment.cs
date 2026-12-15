namespace EquipmentScanner.Domain.Models;

public class Equipment
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public Guid EquipmentTypeId { get; set; }
    public EquipmentType EquipmentType { get; set; } = null!;
    public Guid ProductionObjectId { get; set; }
    public ProductionObject ProductionObject { get; set; } = null!;
    public string? Manufacturer { get; set; }
    public string? Model { get; set; }
    public string? SerialNumber { get; set; }
    public string? Location { get; set; }
    public string? Description { get; set; }
    public string Parameters { get; set; } = "{}";
}
