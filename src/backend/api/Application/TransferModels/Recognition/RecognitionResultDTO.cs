namespace EquipmentScanner.Application.TransferModels.Recognition;

public class RecognitionResultDTO
{
    public Guid ScanId { get; set; }
    public string Status { get; set; } = string.Empty;
    public List<RecognizedCodeDTO>? Codes { get; set; }
    public string? Error { get; set; }
}
