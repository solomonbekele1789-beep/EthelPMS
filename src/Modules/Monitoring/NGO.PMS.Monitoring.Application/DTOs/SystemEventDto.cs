using NGO.PMS.Monitoring.Domain.Enums;

namespace NGO.PMS.Monitoring.Application.DTOs;

public sealed class SystemEventDto
{
    public Guid? TenantId { get; init; }
    public string Fingerprint { get; init; } = string.Empty;
    public SystemEventCategory EventCategory { get; init; }
    public IncidentSeverity Severity { get; init; }
    public string TraceId { get; init; } = string.Empty;
    public string SpanId { get; init; } = string.Empty;
    public Guid? CorrelationId { get; init; }
    public string Module { get; init; } = string.Empty;
    public string? Endpoint { get; init; }
    public int? HttpStatusCode { get; init; }
    public string? ExceptionType { get; init; }
    public string? ErrorCode { get; init; }
    public string ErrorMessage { get; init; } = string.Empty;
    public string? StackTrace { get; init; }
    public DateTimeOffset OccurredAt { get; init; } = DateTimeOffset.UtcNow;
}
