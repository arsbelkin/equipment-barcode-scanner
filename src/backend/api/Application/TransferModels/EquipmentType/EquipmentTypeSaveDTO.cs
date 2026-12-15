using System.ComponentModel.DataAnnotations;

namespace EquipmentScanner.Application.TransferModels.EquipmentType;

public class EquipmentTypeSaveDTO
{
    [Required, StringLength(32)]
    public string Code { get; set; } = string.Empty;
    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;
}
