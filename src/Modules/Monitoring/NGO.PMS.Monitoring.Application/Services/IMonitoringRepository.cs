using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Domain.Entities;
using NGO.PMS.Monitoring.Domain.Enums;

namespace NGO.PMS.Monitoring.Application.Services;

public sealed record IncidentQueryFilter(
    IncidentScope? Scope,
    IncidentSeverity[]? Severities,
    IncidentStatus[]? Statuses,
    string? Module,
    Guid? TenantId,
    DateTimeOffset? FromDate,
    DateTimeOffset? ToDate,
    string? SearchTerm,
    string? SortBy,
    bool IsDescending,
    int Skip,
    int Take);

public interface IMonitoringRepository
{
    Task<Incident?> GetIncidentByIdAsync(Guid id, CancellationToken ct);
    Task<(IReadOnlyList<IncidentSummaryDto> Items, int TotalCount)> GetIncidentsPagedAsync(
        IncidentQueryFilter filter,
        CancellationToken ct);
    Task<IncidentDetailDto?> GetIncidentDetailAsync(
        Guid id,
        bool includeStackTrace,
        CancellationToken ct);
    Task<List<IncidentSummaryDto>> GetRecentIncidentsAsync(
        int count,
        IncidentSeverity[]? severities,
        CancellationToken ct);
    Task<int> GetOpenIncidentCountAsync(CancellationToken ct);
    Task<List<TenantHealthDto>> GetTenantHealthAsync(CancellationToken ct);
    Task<List<AlertThreshold>> GetAlertThresholdsAsync(CancellationToken ct);
    Task<AlertThreshold?> GetAlertThresholdByIdAsync(Guid id, CancellationToken ct);
    Task SaveChangesAsync(CancellationToken ct);
}
