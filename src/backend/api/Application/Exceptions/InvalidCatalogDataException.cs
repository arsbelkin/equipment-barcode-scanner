namespace EquipmentScanner.Application.Exceptions;

public class InvalidCatalogDataException : EquipmentScannerException
{
    public string? Field { get; }

    public InvalidCatalogDataException(string message, string? field = null) : base(message)
    {
        Field = field;
    }
}
