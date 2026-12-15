namespace EquipmentScanner.Application.Exceptions;

public class CatalogForbiddenException : EquipmentScannerException
{
    public CatalogForbiddenException() : base("Изменять каталог может только администратор.") { }
}
