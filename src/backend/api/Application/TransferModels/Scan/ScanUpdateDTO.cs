using System.ComponentModel.DataAnnotations;

namespace EquipmentScanner.Application.TransferModels.Scan;

public class ScanUpdateDTO
{
    [Required, StringLength(255)]
    public string Name { get; set; } = string.Empty;
}
