namespace EquipmentScanner.Application.TransferModels.Recognition;

public class RecognitionRequestDTO
{
    public Guid ScanId { get; set; }
    public string ImageKey { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
}
