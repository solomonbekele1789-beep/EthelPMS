using NGO.PMS.Monitoring.Domain.Enums;

namespace NGO.PMS.Monitoring.Application.DTOs;

public sealed class SystemHealthSummaryDto
{
    public HealthStatus OverallStatus { get; init; }
    public DateTimeOffset LastCheckedAt { get; init; }
    public int ActiveCriticalIncidents { get; init; }
    public int ActiveWarnings { get; init; }
    public int AffectedTenantCount { get; init; }
    public int UnacknowledgedCount { get; init; }
    public List<HealthCheckResultDto> Checks { get; init; } = [];
}

public sealed class HealthCheckResultDto
{
    public string CheckName { get; init; } = string.Empty;
    public string CheckType { get; init; } = string.Empty;
    public HealthStatus Status { get; init; }
    public string? Description { get; init; }
    public int DurationMs { get; init; }
    public DateTimeOffset CheckedAt { get; init; }
}
