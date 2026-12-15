namespace EquipmentScanner.Domain.Models;

public class ScanCode
{
    public Guid Id { get; set; }
    public Guid ScanRequestId { get; set; }
    public ScanRequest ScanRequest { get; set; } = null!;
    public int Position { get; set; }
    public string Text { get; set; } = string.Empty;
    public string Format { get; set; } = string.Empty;
    public Guid? EquipmentId { get; set; }
    public Equipment? Equipment { get; set; }
}
