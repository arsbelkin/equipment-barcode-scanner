namespace EquipmentScanner.Application.Exceptions;

public class InvalidPhotoException : EquipmentScannerException
{
    public InvalidPhotoException(string message) : base(message)
    {
    }
}
