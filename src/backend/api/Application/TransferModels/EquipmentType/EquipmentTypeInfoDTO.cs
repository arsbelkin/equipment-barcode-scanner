namespace EquipmentScanner.Application.TransferModels.EquipmentType;

public class EquipmentTypeInfoDTO
{
    public Guid Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
}
