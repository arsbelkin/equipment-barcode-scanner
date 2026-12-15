using System.Text.Json;
using EquipmentScanner.Application.Exceptions;

namespace EquipmentScanner.Application.Services;

public static class EquipmentParametersValidator
{
    public static void Validate(JsonElement parameters, string equipmentTypeCode)
    {
        if (parameters.ValueKind != JsonValueKind.Object || parameters.GetRawText().Length > 16 * 1024)
            throw Invalid("Характеристики должны быть JSON-объектом размером до 16 КБ.");

        var properties = parameters.EnumerateObject().ToList();
        if (properties.Count > 32 || properties.Select(property => property.Name).Distinct(StringComparer.Ordinal).Count() != properties.Count)
            throw Invalid("Допускается до 32 характеристик с уникальными именами.");
        foreach (var property in properties)
        {
            if (string.IsNullOrWhiteSpace(property.Name) || property.Name.Length > 64 || property.Name.Any(char.IsControl))
                throw Invalid("Некорректное имя характеристики.");
            if (property.Value.ValueKind == JsonValueKind.Number && !property.Value.TryGetDecimal(out _))
                throw Invalid("Число выходит за допустимый диапазон.");
            if (property.Value.ValueKind is JsonValueKind.Array or JsonValueKind.Object
                || property.Value.ValueKind == JsonValueKind.String && property.Value.GetString()!.Contains('\0'))
                throw Invalid("Характеристика должна быть числом, строкой, логическим значением или null.");
        }

        switch (equipmentTypeCode.ToUpperInvariant())
        {
            case "PUMP":
                AllowOnly(properties, "flowM3PerHour", "headMeters", "powerKw");
                Positive(parameters, "flowM3PerHour");
                Positive(parameters, "headMeters");
                if (parameters.TryGetProperty("powerKw", out _))
                    Positive(parameters, "powerKw");
                break;
            case "MOTOR":
                AllowOnly(properties, "powerKw", "rpm");
                Positive(parameters, "powerKw");
                if (!parameters.TryGetProperty("rpm", out var rpm) || rpm.ValueKind != JsonValueKind.Number
                    || !rpm.TryGetInt32(out var speed) || speed <= 0)
                    throw Invalid("rpm должен быть положительным целым числом.");
                break;
            case "PRESSURESENSOR":
                AllowOnly(properties, "minPressureMPa", "maxPressureMPa");
                var minimum = Number(parameters, "minPressureMPa");
                var maximum = Number(parameters, "maxPressureMPa");
                if (minimum < 0 || maximum <= minimum)
                    throw Invalid("Диапазон давления: 0 ≤ minPressureMPa < maxPressureMPa.");
                break;
            case "TANK":
                AllowOnly(properties, "volumeM3");
                Positive(parameters, "volumeM3");
                break;
        }
    }

    private static void AllowOnly(List<JsonProperty> properties, params string[] names)
    {
        if (properties.Any(property => !names.Contains(property.Name, StringComparer.Ordinal)))
            throw Invalid("Набор характеристик не соответствует типу оборудования.");
    }

    private static decimal Number(JsonElement parameters, string name)
    {
        if (!parameters.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Number || !value.TryGetDecimal(out var number))
            throw Invalid($"Характеристика {name} обязательна и должна быть числом.");
        return number;
    }

    private static void Positive(JsonElement parameters, string name)
    {
        if (Number(parameters, name) <= 0)
            throw Invalid($"Характеристика {name} должна быть больше нуля.");
    }

    private static InvalidCatalogDataException Invalid(string message)
    {
        return new InvalidCatalogDataException(message, "parameters");
    }
}
