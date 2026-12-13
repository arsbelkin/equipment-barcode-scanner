using System.ComponentModel.DataAnnotations;

namespace EquipmentScanner.Application.TransferModels.Scan;

public class ScanCreateDTO
{
    [Required]
    public IFormFile File { get; set; } = null!;
}
