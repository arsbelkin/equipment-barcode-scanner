namespace EquipmentScanner.Domain.Models;

public class ProductionObject
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty;
    public string? Description { get; set; }
    public List<Equipment> Equipment { get; set; } = [];
}
