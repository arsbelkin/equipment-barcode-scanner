namespace EquipmentScanner.Application.Exceptions;

public class NotValidScanException : EquipmentScannerException
{
    public NotValidScanException() : base("Фотография для сканирования не найдена.")
    {
    }
}
