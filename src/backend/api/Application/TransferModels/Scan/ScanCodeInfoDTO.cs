namespace EquipmentScanner.Application.TransferModels.Scan;

public class ScanCodeInfoDTO
{
    public string Text { get; set; } = string.Empty;
    public string Format { get; set; } = string.Empty;
    public Guid? EquipmentId { get; set; }
}
