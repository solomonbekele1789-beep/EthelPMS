using NGO.PMS.Monitoring.Domain.Enums;

namespace NGO.PMS.Monitoring.Domain.Entities;

public class SystemEvent
{
    public Guid Id { get; private set; }
    public Guid? TenantId { get; private set; }
    public string Fingerprint { get; private set; } = string.Empty;
    public SystemEventCategory EventCategory { get; private set; }
    public IncidentSeverity Severity { get; private set; }
    public string TraceId { get; private set; } = string.Empty;
    public string SpanId { get; private set; } = string.Empty;
    public Guid? CorrelationId { get; private set; }
    public string Module { get; private set; } = string.Empty;
    public string? Endpoint { get; private set; }
    public int? HttpStatusCode { get; private set; }
    public string? ExceptionType { get; private set; }
    public string? ErrorCode { get; private set; }
    public string ErrorMessage { get; private set; } = string.Empty;
    public string? StackTrace { get; private set; }
    public bool IsProcessed { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }

    private SystemEvent() { }

    public static SystemEvent Create(
        Guid? tenantId,
        string fingerprint,
        SystemEventCategory category,
        IncidentSeverity severity,
        string traceId,
        string spanId,
        Guid? correlationId,
        string module,
        string? endpoint,
        int? httpStatusCode,
        string? exceptionType,
        string? errorCode,
        string errorMessage,
        string? stackTrace,
        DateTimeOffset occurredAt)
    {
        return new SystemEvent
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            Fingerprint = fingerprint,
            EventCategory = category,
            Severity = severity,
            TraceId = traceId,
            SpanId = spanId,
            CorrelationId = correlationId,
            Module = module,
            Endpoint = endpoint,
            HttpStatusCode = httpStatusCode,
            ExceptionType = exceptionType,
            ErrorCode = errorCode,
            ErrorMessage = errorMessage.Length > 2000 ? errorMessage[..2000] : errorMessage,
            StackTrace = stackTrace,
            IsProcessed = false,
            OccurredAt = occurredAt
        };
    }

    public void MarkProcessed() => IsProcessed = true;
}
