using System.Text.Json;
using EquipmentScanner.Application.Configurations;
using EquipmentScanner.Application.Services.Interfaces;
using EquipmentScanner.Application.TransferModels.Recognition;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

namespace EquipmentScanner.Infrastructure.Messaging;

public class RabbitMqRecognitionRequestPublisher : IRecognitionRequestPublisher, IAsyncDisposable
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);
    private readonly RabbitMqOptions _options;
    private readonly ILogger<RabbitMqRecognitionRequestPublisher> _logger;
    private readonly SemaphoreSlim _publishLock;
    private IConnection? _connection;
    private IChannel? _channel;

    public RabbitMqRecognitionRequestPublisher(
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqRecognitionRequestPublisher> logger)
    {
        _options = options.Value;
        _logger = logger;
        _publishLock = new SemaphoreSlim(1, 1);
    }

    public async Task PublishAsync(RecognitionRequestDTO request, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(_options.PublishTimeoutSeconds));
        await _publishLock.WaitAsync(timeout.Token);
        try
        {
            await EnsureConnectedAsync(timeout.Token);
            var body = JsonSerializer.SerializeToUtf8Bytes(request, SerializerOptions);
            var properties = new BasicProperties
            {
                Persistent = true,
                ContentType = "application/json",
                ContentEncoding = "utf-8",
                MessageId = request.ScanId.ToString(),
                Type = "recognition.request"
            };

            // Awaiting BasicPublishAsync also waits for the broker's confirmation.
            await _channel!.BasicPublishAsync(
                exchange: string.Empty,
                routingKey: _options.RequestQueue,
                mandatory: true,
                basicProperties: properties,
                body: body,
                cancellationToken: timeout.Token);
        }
        catch
        {
            await ResetConnectionAsync();
            throw;
        }
        finally
        {
            _publishLock.Release();
        }
    }

    private async Task EnsureConnectedAsync(CancellationToken cancellationToken)
    {
        if (_connection?.IsOpen == true && _channel?.IsOpen == true)
            return;

        await ResetConnectionAsync();
        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password,
            VirtualHost = _options.VirtualHost,
            AutomaticRecoveryEnabled = false,
            RequestedConnectionTimeout = TimeSpan.FromSeconds(_options.PublishTimeoutSeconds)
        };

        _connection = await factory.CreateConnectionAsync("EquipmentScanner.ScanDispatch", cancellationToken);
        var channelOptions = new CreateChannelOptions(
            publisherConfirmationsEnabled: true,
            publisherConfirmationTrackingEnabled: true);
        _channel = await _connection.CreateChannelAsync(channelOptions, cancellationToken);
        await _channel.QueueDeclareAsync(
            queue: _options.RequestQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);
    }

    private async Task ResetConnectionAsync()
    {
        var channel = _channel;
        var connection = _connection;
        _channel = null;
        _connection = null;

        try
        {
            if (channel != null)
                await channel.DisposeAsync();
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Не удалось закрыть канал RabbitMQ");
        }

        try
        {
            if (connection != null)
                await connection.DisposeAsync();
        }
        catch (Exception exception)
        {
            _logger.LogWarning(exception, "Не удалось закрыть соединение RabbitMQ");
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _publishLock.WaitAsync();
        try
        {
            await ResetConnectionAsync();
        }
        finally
        {
            _publishLock.Release();
            _publishLock.Dispose();
        }
    }
}
