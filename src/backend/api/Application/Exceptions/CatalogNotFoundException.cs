namespace EquipmentScanner.Application.Exceptions;

public class CatalogNotFoundException : EquipmentScannerException
{
    public CatalogNotFoundException(string message) : base(message) { }
}
