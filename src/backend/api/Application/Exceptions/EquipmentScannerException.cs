namespace EquipmentScanner.Application.Exceptions;

public abstract class EquipmentScannerException : Exception
{
    protected EquipmentScannerException(string message) : base(message)
    {
    }
}
