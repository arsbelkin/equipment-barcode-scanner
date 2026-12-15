using System.ComponentModel.DataAnnotations;

namespace EquipmentScanner.Application.TransferModels.ProductionObject;

public class ProductionObjectSaveDTO
{
    [Required, StringLength(50)]
    public string Code { get; set; } = string.Empty;
    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;
    [Required, StringLength(100)]
    public string Type { get; set; } = string.Empty;
    [Required, StringLength(250)]
    public string Location { get; set; } = string.Empty;
    [StringLength(1000)]
    public string? Description { get; set; }
}
