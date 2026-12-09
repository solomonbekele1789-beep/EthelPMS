namespace NGO.PMS.Monitoring.Application.DTOs;

public sealed class IncidentOccurrenceDto
{
    public Guid Id { get; init; }
    public Guid SystemEventId { get; init; }
    public Guid? TenantId { get; init; }
    public string? TenantName { get; init; }
    public DateTimeOffset OccurredAt { get; init; }
    public string TraceId { get; init; } = string.Empty;
}
