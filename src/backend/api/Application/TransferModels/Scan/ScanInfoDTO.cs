using System.Text.Json.Serialization;
using EquipmentScanner.Domain.Enums;
using EquipmentScanner.Application.TransferModels.Recognition;

namespace EquipmentScanner.Application.TransferModels.Scan;

public class ScanInfoDTO
{
    public Guid Id { get; set; }
    public string OriginalFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long Size { get; set; }
    public DateTime CreatedTime { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter<ScanStatus>))]
    public ScanStatus Status { get; set; }
    public List<RecognizedCodeDTO> Codes { get; set; } = [];
    public string? Error { get; set; }
    public DateTime? CompletedTime { get; set; }
}
