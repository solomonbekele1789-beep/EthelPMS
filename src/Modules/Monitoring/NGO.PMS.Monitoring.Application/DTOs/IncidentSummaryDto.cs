using NGO.PMS.Monitoring.Domain.Enums;

namespace NGO.PMS.Monitoring.Application.DTOs;

public class IncidentSummaryDto
{
    public Guid Id { get; init; }
    public int IncidentNumber { get; init; }
    public string Title { get; init; } = string.Empty;
    public IncidentScope Scope { get; init; }
    public IncidentSeverity Severity { get; init; }
    public IncidentStatus Status { get; init; }
    public string Category { get; init; } = string.Empty;
    public string? AffectedModule { get; init; }
    public int AffectedTenantCount { get; init; }
    public int OccurrenceCount { get; init; }
    public DateTimeOffset FirstOccurrenceAt { get; init; }
    public DateTimeOffset LastOccurrenceAt { get; init; }
}
