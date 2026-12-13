using EquipmentScanner.Application.Configurations;
using EquipmentScanner.Application.Services.Interfaces;
using Microsoft.Extensions.Options;

namespace EquipmentScanner.Workers;

public class ScanDispatchWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ScanDispatchOptions _options;
    private readonly ILogger<ScanDispatchWorker> _logger;

    public ScanDispatchWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<ScanDispatchOptions> options,
        ILogger<ScanDispatchWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
            return;

        while (!stoppingToken.IsCancellationRequested)
        {
            var delaySeconds = _options.PollIntervalSeconds;
            try
            {
                await using var scope = _scopeFactory.CreateAsyncScope();
                var service = scope.ServiceProvider.GetRequiredService<IScanDispatchService>();
                await service.DispatchPendingScansAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                delaySeconds = _options.RetryDelaySeconds;
                _logger.LogWarning(exception,
                    "Не удалось отправить задания в RabbitMQ. Повтор через {DelaySeconds} секунд", delaySeconds);
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(delaySeconds), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }
}
