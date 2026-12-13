namespace EquipmentScanner.Application.Exceptions;

public class ExistedEmailException : EquipmentScannerException
{
    public ExistedEmailException() : base("Пользователь с таким email уже существует.")
    {
    }
}
