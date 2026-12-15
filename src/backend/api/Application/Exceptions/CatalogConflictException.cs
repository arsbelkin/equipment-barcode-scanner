namespace EquipmentScanner.Application.Exceptions;

public class CatalogConflictException : EquipmentScannerException
{
    public string? Field { get; }

    public CatalogConflictException(string message, string? field = null) : base(message)
    {
        Field = field;
    }
}
