using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NGO.PMS.Monitoring.Infrastructure.Persistence;

namespace NGO.PMS.Monitoring.Infrastructure.Jobs;

/// <summary>
/// Hangfire daily retention job that deletes processed system_events older than 30 days.
/// </summary>
public sealed class PurgeOldSystemEventsJob
{
    private const int RetentionDays = 30;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PurgeOldSystemEventsJob> _logger;

    public PurgeOldSystemEventsJob(
        IServiceScopeFactory scopeFactory,
        ILogger<PurgeOldSystemEventsJob> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task ExecuteAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<MonitoringDbContext>();

            var cutoff = DateTimeOffset.UtcNow.AddDays(-RetentionDays);
            var deleted = await db.SystemEvents
                .Where(e => e.IsProcessed && e.OccurredAt < cutoff)
                .ExecuteDeleteAsync(ct);

            if (deleted > 0)
                _logger.LogInformation("Purged {Count} processed system_events older than {Days} days", deleted, RetentionDays);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in PurgeOldSystemEventsJob");
        }
    }
}
