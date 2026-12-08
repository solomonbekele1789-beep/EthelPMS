using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Application.Services;
using NGO.PMS.Monitoring.Domain.Enums;
using NGO.PMS.Monitoring.Infrastructure.Persistence;
using DomainHealthCheckResult = NGO.PMS.Monitoring.Domain.Entities.HealthCheckResult;
using DomainHealthStatus = NGO.PMS.Monitoring.Domain.Enums.HealthStatus;

namespace NGO.PMS.Monitoring.Infrastructure.Jobs;

public class HealthCheckPollerJob
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<HealthCheckPollerJob> _logger;

    public HealthCheckPollerJob(
        IServiceScopeFactory scopeFactory,
        ILogger<HealthCheckPollerJob> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task ExecuteAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var healthService = scope.ServiceProvider.GetRequiredService<HealthCheckService>();
            var db = scope.ServiceProvider.GetRequiredService<MonitoringDbContext>();
            var channel = scope.ServiceProvider.GetRequiredService<IEventIngestionChannel>();

            var report = await healthService.CheckHealthAsync(ct);

            foreach (var (name, entry) in report.Entries)
            {
                var status = MapStatus(entry.Status);
                var checkType = ClassifyCheckType(name);

                var previous = await db.HealthCheckResults
                    .Where(r => r.CheckName == name)
                    .OrderByDescending(r => r.CheckedAt)
                    .Select(r => r.Status)
                    .FirstOrDefaultAsync(ct);

                var result = DomainHealthCheckResult.Create(
                    checkName: name,
                    checkType: checkType,
                    status: status,
                    description: entry.Description ?? entry.Exception?.Message,
                    durationMs: (int)entry.Duration.TotalMilliseconds,
                    previousStatus: previous == default ? null : previous);

                db.HealthCheckResults.Add(result);

                if (previous != default && status > previous)
                    EmitDegradationEvent(channel, name, status, entry);
            }

            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in HealthCheckPollerJob");
        }
    }

    private static void EmitDegradationEvent(
        IEventIngestionChannel channel,
        string checkName,
        DomainHealthStatus status,
        HealthReportEntry entry)
    {
        try
        {
            var severity = status == DomainHealthStatus.Unhealthy
                ? IncidentSeverity.Critical
                : IncidentSeverity.High;

            channel.TryWrite(new SystemEventDto
            {
                Fingerprint = ErrorFingerprinter.Compute("HealthDegradation", checkName, null),
                EventCategory = SystemEventCategory.HealthDegradation,
                Severity = severity,
                Module = checkName,
                ErrorMessage = $"Health check '{checkName}' degraded to {status}: {entry.Description ?? entry.Exception?.Message ?? "no description"}",
                OccurredAt = DateTimeOffset.UtcNow
            });
        }
        catch
        {
            // Never block
        }
    }

    private static DomainHealthStatus MapStatus(Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus status)
        => status switch
        {
            Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Healthy   => DomainHealthStatus.Healthy,
            Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Degraded  => DomainHealthStatus.Degraded,
            Microsoft.Extensions.Diagnostics.HealthChecks.HealthStatus.Unhealthy => DomainHealthStatus.Unhealthy,
            _                                                                      => DomainHealthStatus.Unknown
        };

    private static HealthCheckType ClassifyCheckType(string checkName) => checkName.ToLowerInvariant() switch
    {
        var n when n.Contains("database") || n.Contains("postgresql") || n.Contains("npgsql") => HealthCheckType.Database,
        var n when n.Contains("hangfire") || n.Contains("worker") || n.Contains("job")        => HealthCheckType.Worker,
        var n when n.Contains("disk") || n.Contains("memory")                                 => HealthCheckType.Infrastructure,
        _                                                                                       => HealthCheckType.Api
    };
}
