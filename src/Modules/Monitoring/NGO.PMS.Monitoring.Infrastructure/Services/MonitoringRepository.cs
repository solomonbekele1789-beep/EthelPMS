using Microsoft.EntityFrameworkCore;
using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Application.Services;
using NGO.PMS.Monitoring.Domain.Entities;
using NGO.PMS.Monitoring.Domain.Enums;
using NGO.PMS.Monitoring.Infrastructure.Persistence;

namespace NGO.PMS.Monitoring.Infrastructure.Services;

public sealed class MonitoringRepository : IMonitoringRepository
{
    private readonly MonitoringDbContext _db;

    public MonitoringRepository(MonitoringDbContext db) => _db = db;

    public Task<Incident?> GetIncidentByIdAsync(Guid id, CancellationToken ct) =>
        _db.Incidents
            .Include(i => i.Notes)
            .FirstOrDefaultAsync(i => i.Id == id, ct);

    public async Task<(IReadOnlyList<IncidentSummaryDto> Items, int TotalCount)> GetIncidentsPagedAsync(
        IncidentQueryFilter filter,
        CancellationToken ct)
    {
        var query = _db.Incidents.AsNoTracking().AsQueryable();

        if (filter.Scope.HasValue)
            query = query.Where(i => i.Scope == filter.Scope.Value);

        if (filter.Severities is { Length: > 0 })
            query = query.Where(i => filter.Severities.Contains(i.Severity));

        if (filter.Statuses is { Length: > 0 })
            query = query.Where(i => filter.Statuses.Contains(i.Status));

        if (!string.IsNullOrWhiteSpace(filter.Module))
            query = query.Where(i => i.AffectedModule == filter.Module);

        if (filter.TenantId.HasValue)
        {
            var tenantId = filter.TenantId.Value;
            query = query.Where(i =>
                i.OrganizationId == tenantId ||
                i.Occurrences.Any(o => o.TenantId == tenantId));
        }

        if (filter.FromDate.HasValue)
            query = query.Where(i => i.LastOccurrenceAt >= filter.FromDate.Value);

        if (filter.ToDate.HasValue)
            query = query.Where(i => i.FirstOccurrenceAt <= filter.ToDate.Value);

        if (!string.IsNullOrWhiteSpace(filter.SearchTerm))
        {
            var term = filter.SearchTerm.Trim().ToLower();
            query = query.Where(i =>
                i.Title.ToLower().Contains(term) ||
                (i.ErrorDescription != null && i.ErrorDescription.ToLower().Contains(term)) ||
                (i.AffectedModule != null && i.AffectedModule.ToLower().Contains(term)));
        }

        var totalCount = await query.CountAsync(ct);

        query = (filter.SortBy?.ToLowerInvariant(), filter.IsDescending) switch
        {
            ("incidentnumber", false) => query.OrderBy(i => i.IncidentNumber),
            ("incidentnumber", true) => query.OrderByDescending(i => i.IncidentNumber),
            ("title", false) => query.OrderBy(i => i.Title),
            ("title", true) => query.OrderByDescending(i => i.Title),
            ("severity", false) => query.OrderBy(i => i.Severity),
            ("severity", true) => query.OrderByDescending(i => i.Severity),
            ("status", false) => query.OrderBy(i => i.Status),
            ("status", true) => query.OrderByDescending(i => i.Status),
            ("scope", false) => query.OrderBy(i => i.Scope),
            ("scope", true) => query.OrderByDescending(i => i.Scope),
            ("occurrencecount", false) => query.OrderBy(i => i.OccurrenceCount),
            ("occurrencecount", true) => query.OrderByDescending(i => i.OccurrenceCount),
            ("firstoccurrenceat", false) => query.OrderBy(i => i.FirstOccurrenceAt),
            ("firstoccurrenceat", true) => query.OrderByDescending(i => i.FirstOccurrenceAt),
            ("lastoccurrenceat", false) => query.OrderBy(i => i.LastOccurrenceAt),
            _ => query.OrderByDescending(i => i.LastOccurrenceAt)
        };

        var items = await query
            .Skip(filter.Skip)
            .Take(filter.Take)
            .Select(i => new IncidentSummaryDto
            {
                Id = i.Id,
                IncidentNumber = i.IncidentNumber,
                Title = i.Title,
                Scope = i.Scope,
                Severity = i.Severity,
                Status = i.Status,
                Category = i.Category,
                AffectedModule = i.AffectedModule,
                AffectedTenantCount = i.AffectedTenantCount,
                OccurrenceCount = i.OccurrenceCount,
                FirstOccurrenceAt = i.FirstOccurrenceAt,
                LastOccurrenceAt = i.LastOccurrenceAt
            })
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public async Task<IncidentDetailDto?> GetIncidentDetailAsync(
        Guid id,
        bool includeStackTrace,
        CancellationToken ct)
    {
        var incident = await _db.Incidents
            .AsNoTracking()
            .Include(i => i.Occurrences)
            .Include(i => i.Notes)
            .FirstOrDefaultAsync(i => i.Id == id, ct);

        if (incident is null)
            return null;

        var orderedOccurrences = incident.Occurrences
            .OrderByDescending(o => o.OccurredAt)
            .Take(100)
            .ToList();

        var eventIds = orderedOccurrences.Select(o => o.SystemEventId).Distinct().ToList();
        var eventsMap = eventIds.Count == 0
            ? new Dictionary<Guid, (string TraceId, string? StackTrace)>()
            : await _db.SystemEvents
                .AsNoTracking()
                .Where(e => eventIds.Contains(e.Id))
                .Select(e => new { e.Id, e.TraceId, e.StackTrace })
                .ToDictionaryAsync(e => e.Id, e => (e.TraceId, e.StackTrace), ct);

        var tenantNames = await GetTenantLookupAsync(ct);

        string? stackTrace = null;
        if (includeStackTrace)
        {
            stackTrace = orderedOccurrences
                .Select(o => eventsMap.TryGetValue(o.SystemEventId, out var ev) ? ev.StackTrace : null)
                .FirstOrDefault(st => !string.IsNullOrEmpty(st));
        }

        var affectedTenants = incident.Occurrences
            .Where(o => o.TenantId.HasValue)
            .GroupBy(o => o.TenantId!.Value)
            .Select(g => new AffectedTenantDto
            {
                TenantId = g.Key,
                TenantName = tenantNames.TryGetValue(g.Key, out var info)
                    ? info.Name
                    : g.Key.ToString()[..8],
                OccurrenceCount = g.Count()
            })
            .OrderByDescending(t => t.OccurrenceCount)
            .ToList();

        return new IncidentDetailDto
        {
            Id = incident.Id,
            IncidentNumber = incident.IncidentNumber,
            Title = incident.Title,
            Scope = incident.Scope,
            Severity = incident.Severity,
            Status = incident.Status,
            Category = incident.Category,
            AffectedModule = incident.AffectedModule,
            AffectedEndpoint = incident.AffectedEndpoint,
            PrimaryErrorCode = incident.PrimaryErrorCode,
            PrimaryExceptionType = incident.PrimaryExceptionType,
            ErrorDescription = incident.ErrorDescription,
            SuspectedRootCause = incident.SuspectedRootCause,
            EmergencyRecommendation = incident.EmergencyRecommendation,
            PermanentRecommendation = incident.PermanentRecommendation,
            FirstOccurrenceAt = incident.FirstOccurrenceAt,
            LastOccurrenceAt = incident.LastOccurrenceAt,
            ResolvedAt = incident.ResolvedAt,
            OccurrenceCount = incident.OccurrenceCount,
            AffectedTenantCount = incident.AffectedTenantCount,
            AssignedTo = incident.AssignedTo,
            AcknowledgedAt = incident.AcknowledgedAt,
            Fingerprint = incident.Fingerprint,
            OrganizationId = incident.OrganizationId,
            StackTrace = stackTrace,
            Occurrences = orderedOccurrences.Select(o => new IncidentOccurrenceDto
            {
                Id = o.Id,
                SystemEventId = o.SystemEventId,
                TenantId = o.TenantId,
                TenantName = o.TenantId.HasValue && tenantNames.TryGetValue(o.TenantId.Value, out var tInfo)
                    ? tInfo.Name
                    : null,
                OccurredAt = o.OccurredAt,
                TraceId = eventsMap.TryGetValue(o.SystemEventId, out var ev) ? ev.TraceId : string.Empty
            }).ToList(),
            Notes = incident.Notes
                .OrderByDescending(n => n.CreatedAt)
                .Select(n => new IncidentNoteDto
                {
                    Id = n.Id,
                    Content = n.Content,
                    CreatedBy = n.CreatedBy,
                    CreatedAt = n.CreatedAt
                }).ToList(),
            AffectedTenants = affectedTenants
        };
    }

    public Task<List<IncidentSummaryDto>> GetRecentIncidentsAsync(
        int count,
        IncidentSeverity[]? severities,
        CancellationToken ct)
    {
        var query = _db.Incidents
            .AsNoTracking()
            .Where(i => i.Status != IncidentStatus.Resolved);

        if (severities is { Length: > 0 })
            query = query.Where(i => severities.Contains(i.Severity));

        return query
            .OrderByDescending(i => i.LastOccurrenceAt)
            .Take(count)
            .Select(i => new IncidentSummaryDto
            {
                Id = i.Id,
                IncidentNumber = i.IncidentNumber,
                Title = i.Title,
                Scope = i.Scope,
                Severity = i.Severity,
                Status = i.Status,
                Category = i.Category,
                AffectedModule = i.AffectedModule,
                AffectedTenantCount = i.AffectedTenantCount,
                OccurrenceCount = i.OccurrenceCount,
                FirstOccurrenceAt = i.FirstOccurrenceAt,
                LastOccurrenceAt = i.LastOccurrenceAt
            })
            .ToListAsync(ct);
    }

    public Task<int> GetOpenIncidentCountAsync(CancellationToken ct) =>
        _db.Incidents.AsNoTracking().CountAsync(i => i.Status != IncidentStatus.Resolved, ct);

    public async Task<List<TenantHealthDto>> GetTenantHealthAsync(CancellationToken ct)
    {
        var tenants = await GetTenantLookupAsync(ct);

        var openIncidentRows = await _db.Incidents
            .AsNoTracking()
            .Where(i => i.Status != IncidentStatus.Resolved)
            .SelectMany(
                i => i.Occurrences.Where(o => o.TenantId.HasValue).Select(o => o.TenantId!.Value).Distinct(),
                (incident, tenantId) => new
                {
                    TenantId = tenantId,
                    incident.Severity,
                    incident.LastOccurrenceAt
                })
            .ToListAsync(ct);

        var byTenant = openIncidentRows
            .GroupBy(r => r.TenantId)
            .ToDictionary(
                g => g.Key,
                g => (
                    Count: g.Count(),
                    WorstSeverity: g.Min(x => x.Severity),
                    LastActivity: (DateTimeOffset?)g.Max(x => x.LastOccurrenceAt)
                ));

        var results = new List<TenantHealthDto>();
        foreach (var (tenantId, info) in tenants)
        {
            if (byTenant.TryGetValue(tenantId, out var stats))
            {
                var status = stats.WorstSeverity switch
                {
                    IncidentSeverity.Critical => "Critical",
                    IncidentSeverity.High => "Incident",
                    IncidentSeverity.Medium or IncidentSeverity.Low => "Warning",
                    _ => "Healthy"
                };

                results.Add(new TenantHealthDto
                {
                    TenantId = tenantId,
                    TenantName = info.Name,
                    Plan = info.Plan,
                    Status = status,
                    ActiveIncidentCount = stats.Count,
                    LastActivityAt = stats.LastActivity
                });
            }
            else
            {
                results.Add(new TenantHealthDto
                {
                    TenantId = tenantId,
                    TenantName = info.Name,
                    Plan = info.Plan,
                    Status = "Healthy",
                    ActiveIncidentCount = 0,
                    LastActivityAt = null
                });
            }
        }

        // Also include any tenant IDs seen in incidents that weren't in platform.tenants
        foreach (var (tenantId, stats) in byTenant)
        {
            if (tenants.ContainsKey(tenantId)) continue;

            var status = stats.WorstSeverity switch
            {
                IncidentSeverity.Critical => "Critical",
                IncidentSeverity.High => "Incident",
                IncidentSeverity.Medium or IncidentSeverity.Low => "Warning",
                _ => "Healthy"
            };

            results.Add(new TenantHealthDto
            {
                TenantId = tenantId,
                TenantName = tenantId.ToString()[..8],
                Plan = "Standard",
                Status = status,
                ActiveIncidentCount = stats.Count,
                LastActivityAt = stats.LastActivity
            });
        }

        return results
            .OrderByDescending(t => t.Status switch
            {
                "Critical" => 3,
                "Incident" => 2,
                "Warning" => 1,
                _ => 0
            })
            .ThenByDescending(t => t.ActiveIncidentCount)
            .ThenBy(t => t.TenantName)
            .ToList();
    }

    public Task<List<AlertThreshold>> GetAlertThresholdsAsync(CancellationToken ct) =>
        _db.AlertThresholds.AsNoTracking().OrderBy(t => t.MetricName).ToListAsync(ct);

    public Task<AlertThreshold?> GetAlertThresholdByIdAsync(Guid id, CancellationToken ct) =>
        _db.AlertThresholds.FirstOrDefaultAsync(t => t.Id == id, ct);

    public Task SaveChangesAsync(CancellationToken ct) => _db.SaveChangesAsync(ct);

    private async Task<Dictionary<Guid, (string Name, string Plan)>> GetTenantLookupAsync(CancellationToken ct)
    {
        try
        {
            var rows = await _db.Database
                .SqlQuery<TenantRow>(
                    $"""SELECT id AS "Id", name AS "Name", COALESCE(subscription_tier, 'Standard') AS "Plan" FROM platform.tenants WHERE status = 'Active'""")
                .ToListAsync(ct);

            return rows.ToDictionary(r => r.Id, r => (r.Name, r.Plan));
        }
        catch
        {
            return new Dictionary<Guid, (string Name, string Plan)>();
        }
    }

    private sealed class TenantRow
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = string.Empty;
        public string Plan { get; init; } = "Standard";
    }
}
