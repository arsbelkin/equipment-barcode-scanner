namespace EquipmentScanner.Application.Exceptions;

public class InvalidScanNameException : EquipmentScannerException
{
    public InvalidScanNameException() : base("Название должно содержать от 1 до 255 символов без управляющих символов.")
    {
    }
}
