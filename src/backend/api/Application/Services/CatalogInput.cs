using System.Text.RegularExpressions;
using EquipmentScanner.Application.Exceptions;

namespace EquipmentScanner.Application.Services;

public static class CatalogInput
{
    public static string Code(string value, int maximumLength)
    {
        var code = value.Trim().ToUpperInvariant();
        if (code.Length > maximumLength || !Regex.IsMatch(code, "^[A-Z0-9][A-Z0-9._-]*$"))
            throw new InvalidCatalogDataException("Код должен содержать латинские буквы, цифры, дефис, точку или подчёркивание.", "code");
        return code;
    }

    public static string RequiredText(string value, string field)
    {
        var text = value.Trim();
        if (text.Length == 0 || text.Any(char.IsControl))
            throw new InvalidCatalogDataException("Заполните поле без управляющих символов.", field);
        return text;
    }

    public static string? OptionalText(string? value, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        return RequiredText(value, field);
    }
}
