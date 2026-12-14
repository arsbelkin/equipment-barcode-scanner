using System.Text.Json;
using EquipmentScanner.Application.Exceptions;
using EquipmentScanner.Application.Repositories.Interfaces;
using EquipmentScanner.Application.Services.Interfaces;
using EquipmentScanner.Application.TransferModels.Recognition;
using EquipmentScanner.Domain.Enums;

namespace EquipmentScanner.Application.Services;

public class RecognitionResultService : IRecognitionResultService
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);
    private readonly IScanRepository _scanRepository;
    private readonly ILogger<RecognitionResultService> _logger;

    public RecognitionResultService(IScanRepository scanRepository, ILogger<RecognitionResultService> logger)
    {
        _scanRepository = scanRepository;
        _logger = logger;
    }

    public async Task ApplyResultAsync(RecognitionResultDTO result, CancellationToken cancellationToken)
    {
        if (result.ScanId == Guid.Empty || result.Codes == null || result.Codes.Count > 32
            || result.Codes.Any(code => code == null || code.Text == null || code.Text.Length > 8192
                || string.IsNullOrWhiteSpace(code.Format) || code.Format.Length > 64))
            throw new InvalidRecognitionResultException();

        ScanStatus status;
        if (result.Status == "Completed" && result.Error == null)
            // Handle empty results from older Python workers as well.
            status = result.Codes.Count > 0 ? ScanStatus.Completed : ScanStatus.NotRecognized;
        else if (result.Status == "NotRecognized" && result.Codes.Count == 0 && result.Error == null)
            status = ScanStatus.NotRecognized;
        else if (result.Status == "Failed" && result.Codes.Count == 0
                 && !string.IsNullOrWhiteSpace(result.Error) && result.Error.Length <= 500
                 && !result.Error.Contains('\0'))
            status = ScanStatus.Failed;
        else
            throw new InvalidRecognitionResultException();

        var codesJson = JsonSerializer.Serialize(result.Codes, SerializerOptions);
        var saved = await _scanRepository.SaveRecognitionResultAsync(
            result.ScanId, status, codesJson, result.Error, cancellationToken);
        if (saved)
            _logger.LogInformation("Сохранён результат распознавания {ScanId}: {Status}", result.ScanId, status);
        else
            _logger.LogWarning("Результат {ScanId} пропущен: запись отсутствует или уже обработана", result.ScanId);
    }
}
