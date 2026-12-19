using System.Text.Json;
using CardManagement.Api.Configuration;
using Confluent.Kafka;
using Microsoft.Extensions.Options;

namespace CardManagement.Api.Infrastructure;

public interface IKafkaProducer
{
    Task PublishCardEventAsync(string eventType, object data, CancellationToken ct = default);
    Task PublishWalletEventAsync(string eventType, object data, CancellationToken ct = default);
}

public sealed class KafkaProducer : IKafkaProducer, IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly KafkaSettings _settings;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<KafkaProducer> _logger;

    public KafkaProducer(IOptions<KafkaSettings> settings, IServiceScopeFactory scopeFactory, ILogger<KafkaProducer> logger)
    {
        _settings = settings.Value;
        _scopeFactory = scopeFactory;
        _logger = logger;

        var config = new ProducerConfig
        {
            BootstrapServers = _settings.BootstrapServers,
            ClientId = _settings.ClientId,
            Acks = Acks.All,
            EnableIdempotence = true,
            MessageSendMaxRetries = 3,
            // Give up on an event after 30s instead of the 5-minute default.
            MessageTimeoutMs = 30000
        };

        if (!string.IsNullOrEmpty(_settings.SecurityProtocol) &&
            Enum.TryParse<SecurityProtocol>(_settings.SecurityProtocol, true, out var protocol))
            config.SecurityProtocol = protocol;

        if (config.SecurityProtocol is SecurityProtocol.Ssl or SecurityProtocol.SaslSsl)
        {
            config.SslEndpointIdentificationAlgorithm = SslEndpointIdentificationAlgorithm.Https;
            if (!string.IsNullOrEmpty(_settings.SslCaLocation))
                config.SslCaLocation = _settings.SslCaLocation;
        }

        if (!string.IsNullOrEmpty(_settings.SaslMechanism))
        {
            if (Enum.TryParse<SaslMechanism>(_settings.SaslMechanism, true, out var mechanism))
                config.SaslMechanism = mechanism;
            config.SaslUsername = _settings.SaslUsername;
            config.SaslPassword = _settings.SaslPassword;
        }

        _producer = new ProducerBuilder<string, string>(config).Build();
    }

    public Task PublishCardEventAsync(string eventType, object data, CancellationToken ct = default)
        => PublishAsync(_settings.CardEventsTopic, eventType, data, ct);

    public Task PublishWalletEventAsync(string eventType, object data, CancellationToken ct = default)
        => PublishAsync(_settings.WalletEventsTopic, eventType, data, ct);

    private Task PublishAsync(string topic, string eventType, object data, CancellationToken ct)
    {
        string? orgId = null;
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var tenantCtx = scope.ServiceProvider.GetService<ITenantContext>();
            orgId = tenantCtx?.OrgId;
        }
        catch { /* best-effort tenant resolution */ }

        var cloudEvent = new
        {
            specversion = "1.0",
            type = eventType,
            source = "/card-management-api",
            id = Guid.NewGuid().ToString(),
            time = DateTime.UtcNow.ToString("O"),
            datacontenttype = "application/json",
            subject = orgId,
            data
        };

        var json = JsonSerializer.Serialize(cloudEvent, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });
        var key = orgId ?? "unknown";

        // Fire and forget: the card or wallet change is already saved, so a slow or missing broker
        // must never hold up the tap at the counter. Delivery problems are only logged.
        try
        {
            _producer.Produce(topic, new Message<string, string> { Key = key, Value = json }, report =>
            {
                if (report.Error.IsError)
                    _logger.LogError("Failed to publish {EventType} to {Topic}: {Reason}", eventType, topic, report.Error.Reason);
                else
                    _logger.LogDebug("Published {EventType} to {Topic} partition {Partition} offset {Offset}",
                        eventType, topic, report.Partition.Value, report.Offset.Value);
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to queue {EventType} for {Topic}", eventType, topic);
        }

        return Task.CompletedTask;
    }

    public void Dispose()
    {
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
    }
}

/// <summary>Used when Kafka:BootstrapServers is empty, e.g. in Azure where no broker runs yet.</summary>
public sealed class NoOpKafkaProducer : IKafkaProducer
{
    public Task PublishCardEventAsync(string eventType, object data, CancellationToken ct = default) => Task.CompletedTask;
    public Task PublishWalletEventAsync(string eventType, object data, CancellationToken ct = default) => Task.CompletedTask;
}
