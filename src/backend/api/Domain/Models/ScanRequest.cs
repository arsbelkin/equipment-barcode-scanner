using EquipmentScanner.Domain.Enums;

namespace EquipmentScanner.Domain.Models;

public class ScanRequest
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long Size { get; set; }
    public DateTime CreatedTime { get; set; }
    public ScanStatus Status { get; set; }
    public List<ScanCode> Codes { get; set; } = [];
    public string? Error { get; set; }
    public DateTime? CompletedTime { get; set; }
}
