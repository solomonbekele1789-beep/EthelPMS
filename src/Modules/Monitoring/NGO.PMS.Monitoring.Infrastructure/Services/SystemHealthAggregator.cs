using Microsoft.EntityFrameworkCore;
using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Application.Services;
using NGO.PMS.Monitoring.Domain.Enums;
using NGO.PMS.Monitoring.Infrastructure.Persistence;

namespace NGO.PMS.Monitoring.Infrastructure.Services;

public sealed class SystemHealthAggregator : ISystemHealthAggregator
{
    private readonly MonitoringDbContext _db;

    public SystemHealthAggregator(MonitoringDbContext db) => _db = db;

    public async Task<SystemHealthSummaryDto> GetSummaryAsync(CancellationToken ct)
    {
        var latestChecks = await _db.HealthCheckResults
            .GroupBy(r => r.CheckName)
            .Select(g => g.OrderByDescending(r => r.CheckedAt).First())
            .ToListAsync(ct);

        var overallStatus = latestChecks.Count == 0
            ? HealthStatus.Unknown
            : latestChecks.Max(c => c.Status);

        var lastCheckedAt = latestChecks.Count == 0
            ? DateTimeOffset.UtcNow
            : latestChecks.Max(c => c.CheckedAt);

        var openIncidents = await _db.Incidents
            .Where(i => i.Status != IncidentStatus.Resolved)
            .ToListAsync(ct);

        return new SystemHealthSummaryDto
        {
            OverallStatus = overallStatus,
            LastCheckedAt = lastCheckedAt,
            ActiveCriticalIncidents = openIncidents.Count(i => i.Severity == IncidentSeverity.Critical),
            ActiveWarnings = openIncidents.Count(i => i.Severity == IncidentSeverity.Medium || i.Severity == IncidentSeverity.Low),
            AffectedTenantCount = openIncidents.Sum(i => i.AffectedTenantCount),
            UnacknowledgedCount = openIncidents.Count(i => i.Status == IncidentStatus.New),
            Checks = latestChecks.Select(c => new HealthCheckResultDto
            {
                CheckName = c.CheckName,
                CheckType = c.CheckType.ToString(),
                Status = c.Status,
                Description = c.Description,
                DurationMs = c.DurationMs,
                CheckedAt = c.CheckedAt
            }).ToList()
        };
    }
}
