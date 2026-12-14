namespace EquipmentScanner.Application.Exceptions;

public class InvalidRecognitionResultException : EquipmentScannerException
{
    public InvalidRecognitionResultException() : base("Некорректный результат распознавания.")
    {
    }
}
