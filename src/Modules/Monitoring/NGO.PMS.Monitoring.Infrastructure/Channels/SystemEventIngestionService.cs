using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NGO.PMS.Monitoring.Domain.Entities;
using NGO.PMS.Monitoring.Infrastructure.Persistence;

namespace NGO.PMS.Monitoring.Infrastructure.Channels;

public sealed class SystemEventIngestionService : BackgroundService
{
    private readonly EventIngestionChannel _channel;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SystemEventIngestionService> _logger;
    private const int BatchSize = 50;

    public SystemEventIngestionService(
        EventIngestionChannel channel,
        IServiceScopeFactory scopeFactory,
        ILogger<SystemEventIngestionService> logger)
    {
        _channel = channel;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var batch = new List<SystemEvent>(BatchSize);

        await foreach (var dto in _channel.Reader.ReadAllAsync(stoppingToken))
        {
            var evt = SystemEvent.Create(
                dto.TenantId,
                dto.Fingerprint,
                dto.EventCategory,
                dto.Severity,
                dto.TraceId,
                dto.SpanId,
                dto.CorrelationId,
                dto.Module,
                dto.Endpoint,
                dto.HttpStatusCode,
                dto.ExceptionType,
                dto.ErrorCode,
                dto.ErrorMessage,
                dto.StackTrace,
                dto.OccurredAt);

            batch.Add(evt);

            if (batch.Count >= BatchSize || !_channel.Reader.TryPeek(out _))
            {
                await FlushBatchAsync(batch, stoppingToken);
                batch.Clear();
            }
        }

        if (batch.Count > 0)
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            await FlushBatchAsync(batch, cts.Token);
        }
    }

    private async Task FlushBatchAsync(List<SystemEvent> batch, CancellationToken ct)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<MonitoringDbContext>();
            db.SystemEvents.AddRange(batch);
            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to persist {Count} monitoring events", batch.Count);
        }
    }
}
