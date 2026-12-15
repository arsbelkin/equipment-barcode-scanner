namespace EquipmentScanner.Domain.Models;

public class EquipmentType
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public List<Equipment> Equipment { get; set; } = [];
}
