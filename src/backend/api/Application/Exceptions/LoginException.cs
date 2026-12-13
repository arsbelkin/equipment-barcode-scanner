namespace EquipmentScanner.Application.Exceptions;

public class LoginException : EquipmentScannerException
{
    public LoginException() : base("Неверный email или пароль.")
    {
    }
}
