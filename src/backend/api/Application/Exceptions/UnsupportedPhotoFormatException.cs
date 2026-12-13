namespace EquipmentScanner.Application.Exceptions;

public class UnsupportedPhotoFormatException : EquipmentScannerException
{
    public UnsupportedPhotoFormatException() : base("Поддерживаются только фотографии JPEG и PNG.")
    {
    }
}
