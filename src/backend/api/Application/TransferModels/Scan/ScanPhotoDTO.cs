namespace EquipmentScanner.Application.TransferModels.Scan;

public class ScanPhotoDTO
{
    public Stream Content { get; set; } = Stream.Null;
    public string ContentType { get; set; } = string.Empty;
}
