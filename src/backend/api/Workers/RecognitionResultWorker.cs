using System.Text.Json;
using EquipmentScanner.Application.Configurations;
using EquipmentScanner.Application.Exceptions;
using EquipmentScanner.Application.Services.Interfaces;
using EquipmentScanner.Application.TransferModels.Recognition;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace EquipmentScanner.Workers;

public class RecognitionResultWorker : BackgroundService
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly RabbitMqOptions _rabbitOptions;
    private readonly RecognitionResultOptions _options;
    private readonly ILogger<RecognitionResultWorker> _logger;

    public RecognitionResultWorker(
        IServiceScopeFactory scopeFactory,
        IOptions<RabbitMqOptions> rabbitOptions,
        IOptions<RecognitionResultOptions> options,
        ILogger<RecognitionResultWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _rabbitOptions = rabbitOptions.Value;
        _options = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Enabled)
            return;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeResultsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogWarning(exception, "Приём результатов прерван. Повтор через {DelaySeconds} секунд",
                    _options.RetryDelaySeconds);
            }

            try
            {
                await Task.Delay(TimeSpan.FromSeconds(_options.RetryDelaySeconds), stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    private async Task ConsumeResultsAsync(CancellationToken cancellationToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = _rabbitOptions.HostName,
            Port = _rabbitOptions.Port,
            UserName = _rabbitOptions.UserName,
            Password = _rabbitOptions.Password,
            VirtualHost = _rabbitOptions.VirtualHost,
            AutomaticRecoveryEnabled = false,
            RequestedConnectionTimeout = TimeSpan.FromSeconds(_rabbitOptions.PublishTimeoutSeconds)
        };

        await using var connection = await factory.CreateConnectionAsync("EquipmentScanner.RecognitionResults", cancellationToken);
        var channelOptions = new CreateChannelOptions(
            publisherConfirmationsEnabled: true, publisherConfirmationTrackingEnabled: true);
        await using var channel = await connection.CreateChannelAsync(channelOptions, cancellationToken);
        await channel.QueueDeclareAsync(_rabbitOptions.ResultQueue, true, false, false, null,
            cancellationToken: cancellationToken);
        await channel.QueueDeclareAsync(_rabbitOptions.FailedResultQueue, true, false, false, null,
            cancellationToken: cancellationToken);
        await channel.BasicQosAsync(0, 1, false, cancellationToken);

        var sessionEnded = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        connection.ConnectionShutdownAsync += (_, _) =>
        {
            sessionEnded.TrySetResult();
            return Task.CompletedTask;
        };
        channel.ChannelShutdownAsync += (_, _) =>
        {
            sessionEnded.TrySetResult();
            return Task.CompletedTask;
        };
        var consumer = new AsyncEventingBasicConsumer(channel);
        consumer.UnregisteredAsync += (_, _) =>
        {
            sessionEnded.TrySetResult();
            return Task.CompletedTask;
        };
        consumer.ReceivedAsync += async (_, delivery) =>
        {
            try
            {
                await HandleResultAsync(channel, delivery, cancellationToken);
            }
            catch (Exception exception)
            {
                // Closing the session requeues unacknowledged results, including DB failures.
                sessionEnded.TrySetException(exception);
            }
        };

        await channel.BasicConsumeAsync(_rabbitOptions.ResultQueue, false, consumer, cancellationToken);
        _logger.LogInformation("Ожидание результатов распознавания в {Queue}", _rabbitOptions.ResultQueue);
        await sessionEnded.Task.WaitAsync(cancellationToken);
    }

    private async Task HandleResultAsync(IChannel channel, BasicDeliverEventArgs delivery,
        CancellationToken cancellationToken)
    {
        try
        {
            if (delivery.Body.Length > 1024 * 1024)
                throw new InvalidRecognitionResultException();
            var result = JsonSerializer.Deserialize<RecognitionResultDTO>(delivery.Body.Span, SerializerOptions);
            if (result == null || delivery.BasicProperties.MessageId != result.ScanId.ToString())
                throw new InvalidRecognitionResultException();

            await using var scope = _scopeFactory.CreateAsyncScope();
            var service = scope.ServiceProvider.GetRequiredService<IRecognitionResultService>();
            await service.ApplyResultAsync(result, cancellationToken);
        }
        catch (Exception exception) when (exception is JsonException or InvalidRecognitionResultException)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(TimeSpan.FromSeconds(_rabbitOptions.PublishTimeoutSeconds));
            var properties = new BasicProperties
            {
                Persistent = true,
                ContentType = delivery.BasicProperties.ContentType ?? "application/octet-stream",
                MessageId = delivery.BasicProperties.MessageId,
                Headers = new Dictionary<string, object?> { ["failure_reason"] = "Invalid recognition result" }
            };
            await channel.BasicPublishAsync(string.Empty, _rabbitOptions.FailedResultQueue, true,
                properties, delivery.Body, timeout.Token);
            _logger.LogWarning("Некорректный результат {MessageId} перемещён в очередь ошибок",
                delivery.BasicProperties.MessageId);
        }

        // Acknowledge only after the database commit or confirmed forwarding to the failed queue.
        await channel.BasicAckAsync(delivery.DeliveryTag, false, cancellationToken);
    }
}
