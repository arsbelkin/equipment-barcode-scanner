namespace EquipmentScanner.Application.Exceptions;

public class NotValidUserException : EquipmentScannerException
{
    public NotValidUserException() : base("Не удалось определить пользователя.")
    {
    }
}
