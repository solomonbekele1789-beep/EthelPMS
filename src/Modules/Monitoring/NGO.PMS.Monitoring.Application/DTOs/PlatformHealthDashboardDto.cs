namespace NGO.PMS.Monitoring.Application.DTOs;

public sealed class PlatformHealthDashboardDto
{
    public SystemHealthSummaryDto HealthSummary { get; init; } = new();
    public List<IncidentSummaryDto> RecentIncidents { get; init; } = [];
    public List<IncidentSummaryDto> ActiveWarnings { get; init; } = [];
    public List<TenantHealthDto> UnhealthyTenants { get; init; } = [];
    public int TotalOpenIncidents { get; init; }
}
