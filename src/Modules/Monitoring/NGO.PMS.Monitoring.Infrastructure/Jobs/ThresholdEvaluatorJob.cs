using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Logging;
using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Application.Services;
using NGO.PMS.Monitoring.Domain.Entities;
using NGO.PMS.Monitoring.Domain.Enums;
using NGO.PMS.Monitoring.Infrastructure.Persistence;

namespace NGO.PMS.Monitoring.Infrastructure.Jobs;

/// <summary>
/// Hangfire recurring job (every 5 minutes) that evaluates live infrastructure metrics
/// against configured alert thresholds and promotes sustained breaches to incidents.
/// </summary>
public sealed class ThresholdEvaluatorJob
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly HealthCheckService _healthCheckService;
    private readonly IEventIngestionChannel _channel;
    private readonly ILogger<ThresholdEvaluatorJob> _logger;

    public ThresholdEvaluatorJob(
        IServiceScopeFactory scopeFactory,
        HealthCheckService healthCheckService,
        IEventIngestionChannel channel,
        ILogger<ThresholdEvaluatorJob> logger)
    {
        _scopeFactory = scopeFactory;
        _healthCheckService = healthCheckService;
        _channel = channel;
        _logger = logger;
    }

    public async Task ExecuteAsync(CancellationToken ct)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<MonitoringDbContext>();

            var thresholds = await db.AlertThresholds
                .Where(t => t.IsEnabled)
                .ToListAsync(ct);

            if (thresholds.Count == 0)
                return;

            var healthReport = await _healthCheckService.CheckHealthAsync(ct);
            var metrics = ExtractMetrics(healthReport);

            foreach (var threshold in thresholds)
            {
                if (!TryResolveMetricValue(threshold.MetricName, metrics, out var currentValue))
                    continue;

                if (currentValue >= threshold.WarningThreshold)
                {
                    threshold.RecordBreach();
                    var isCritical = currentValue >= threshold.CriticalThreshold;
                    var severity = isCritical ? IncidentSeverity.Critical : IncidentSeverity.Medium;
                    var fingerprint = ErrorFingerprinter.Compute("ThresholdBreach", "Infrastructure", threshold.MetricName);

                    _channel.TryWrite(new SystemEventDto
                    {
                        Fingerprint = fingerprint,
                        EventCategory = SystemEventCategory.ThresholdBreach,
                        Severity = severity,
                        TraceId = Guid.NewGuid().ToString("N"),
                        SpanId = Guid.NewGuid().ToString("N")[..16],
                        Module = "Infrastructure",
                        Endpoint = threshold.MetricName,
                        ErrorCode = "THRESHOLD_BREACH",
                        ErrorMessage = $"Metric '{threshold.MetricName}' at {currentValue:F1}% exceeded " +
                                       $"{(isCritical ? "critical" : "warning")} threshold " +
                                       $"({(isCritical ? threshold.CriticalThreshold : threshold.WarningThreshold):F1}%). " +
                                       $"Consecutive breaches: {threshold.ConsecutiveBreachesCurrent}/{threshold.ConsecutiveBreachesForIncident}.",
                        OccurredAt = DateTimeOffset.UtcNow
                    });

                    if (threshold.ConsecutiveBreachesCurrent >= threshold.ConsecutiveBreachesForIncident)
                    {
                        await EnsureThresholdIncidentAsync(db, threshold, currentValue, isCritical, fingerprint, ct);
                    }
                }
                else if (threshold.ConsecutiveBreachesCurrent > 0)
                {
                    threshold.ResetBreaches();
                }
            }

            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in ThresholdEvaluatorJob");
        }
    }

    private static async Task EnsureThresholdIncidentAsync(
        MonitoringDbContext db,
        AlertThreshold threshold,
        decimal currentValue,
        bool isCritical,
        string fingerprint,
        CancellationToken ct)
    {
        var openIncident = await db.Incidents
            .FirstOrDefaultAsync(i => i.Fingerprint == fingerprint && i.Status != IncidentStatus.Resolved, ct);

        if (openIncident is not null)
            return;

        var severity = isCritical ? IncidentSeverity.Critical : IncidentSeverity.High;
        var incident = Incident.Create(
            title: $"Proactive Alert: {threshold.MetricName} at {currentValue:F1}%",
            scope: IncidentScope.Platform,
            severity: severity,
            category: SystemEventCategory.ThresholdBreach.ToString(),
            fingerprint: fingerprint,
            module: "Infrastructure",
            endpoint: threshold.MetricName,
            exceptionType: "ThresholdBreach",
            errorCode: "THRESHOLD_BREACH",
            description: $"Metric '{threshold.MetricName}' breached threshold for " +
                         $"{threshold.ConsecutiveBreachesCurrent} consecutive evaluations (current: {currentValue:F1}%).",
            rootCause: $"Sustained resource utilization above configured threshold ({threshold.WarningThreshold:F1}% / {threshold.CriticalThreshold:F1}%).",
            emergencyFix: "Inspect host resources and relieve load or free capacity immediately.",
            permanentFix: "Scale infrastructure capacity or optimize workload resource consumption.",
            firstOccurrence: DateTimeOffset.UtcNow,
            organizationId: null);

        db.Incidents.Add(incident);
    }

    private static Dictionary<string, decimal> ExtractMetrics(HealthReport report)
    {
        var result = new Dictionary<string, decimal>(StringComparer.OrdinalIgnoreCase);

        foreach (var (name, entry) in report.Entries)
        {
            if (entry.Data.TryGetValue("used_pct", out var raw) &&
                decimal.TryParse(raw?.ToString(), out var pct))
            {
                result[name] = pct;
            }
        }

        return result;
    }

    private static bool TryResolveMetricValue(
        string metricName,
        Dictionary<string, decimal> metrics,
        out decimal value)
    {
        if (metrics.TryGetValue(metricName, out value))
            return true;

        var lower = metricName.ToLowerInvariant();
        if (lower.Contains("memory") && metrics.TryGetValue("memory", out value))
            return true;

        if (lower.Contains("disk") && metrics.TryGetValue("disk_space", out value))
            return true;

        value = 0;
        return false;
    }
}
