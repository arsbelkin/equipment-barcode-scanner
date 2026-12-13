namespace EquipmentScanner.Application.Exceptions;

public class PhotoTooLargeException : EquipmentScannerException
{
    public PhotoTooLargeException() : base("Размер фотографии не должен превышать 10 МБ.")
    {
    }
}
