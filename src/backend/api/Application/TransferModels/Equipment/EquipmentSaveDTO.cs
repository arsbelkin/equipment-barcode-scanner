using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace EquipmentScanner.Application.TransferModels.Equipment;

public class EquipmentSaveDTO
{
    [Required, StringLength(50)]
    public string Code { get; set; } = string.Empty;
    [Required, StringLength(150)]
    public string Name { get; set; } = string.Empty;
    public Guid EquipmentTypeId { get; set; }
    public Guid ProductionObjectId { get; set; }
    [StringLength(100)]
    public string? Manufacturer { get; set; }
    [StringLength(100)]
    public string? Model { get; set; }
    [StringLength(100)]
    public string? SerialNumber { get; set; }
    [StringLength(250)]
    public string? Location { get; set; }
    [StringLength(1000)]
    public string? Description { get; set; }
    [Required]
    public JsonElement? Parameters { get; set; }
}
