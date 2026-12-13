using EquipmentScanner.Application.Configurations;
using EquipmentScanner.Application.Repositories.Interfaces;
using EquipmentScanner.Application.Services.Interfaces;
using EquipmentScanner.Application.TransferModels.Recognition;
using Microsoft.Extensions.Options;

namespace EquipmentScanner.Application.Services;

public class ScanDispatchService : IScanDispatchService
{
    private readonly IScanRepository _scanRepository;
    private readonly IRecognitionRequestPublisher _publisher;
    private readonly ScanDispatchOptions _options;
    private readonly ILogger<ScanDispatchService> _logger;

    public ScanDispatchService(
        IScanRepository scanRepository,
        IRecognitionRequestPublisher publisher,
        IOptions<ScanDispatchOptions> options,
        ILogger<ScanDispatchService> logger)
    {
        _scanRepository = scanRepository;
        _publisher = publisher;
        _options = options.Value;
        _logger = logger;
    }

    public async Task DispatchPendingScansAsync(CancellationToken cancellationToken)
    {
        var scans = await _scanRepository.GetPendingScansAsync(_options.BatchSize, cancellationToken);
        foreach (var scan in scans)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var request = new RecognitionRequestDTO
            {
                ScanId = scan.Id,
                ImageKey = scan.StoredFileName,
                ContentType = scan.ContentType
            };

            await _publisher.PublishAsync(request, cancellationToken);
            await _scanRepository.MarkScanAsQueuedAsync(scan.Id, cancellationToken);
            _logger.LogInformation("Задание сканирования {ScanId} отправлено в RabbitMQ", scan.Id);
        }
    }
}
