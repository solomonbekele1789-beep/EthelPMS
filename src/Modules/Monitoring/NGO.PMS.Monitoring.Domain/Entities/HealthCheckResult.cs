using NGO.PMS.Monitoring.Domain.Enums;

namespace NGO.PMS.Monitoring.Domain.Entities;

public class HealthCheckResult
{
    public Guid Id { get; private set; }
    public string CheckName { get; private set; } = string.Empty;
    public HealthCheckType CheckType { get; private set; }
    public HealthStatus Status { get; private set; }
    public string? Description { get; private set; }
    public int DurationMs { get; private set; }
    public HealthStatus? PreviousStatus { get; private set; }
    public DateTimeOffset CheckedAt { get; private set; }

    private HealthCheckResult() { }

    public static HealthCheckResult Create(
        string checkName,
        HealthCheckType checkType,
        HealthStatus status,
        string? description,
        int durationMs,
        HealthStatus? previousStatus)
    {
        return new HealthCheckResult
        {
            Id = Guid.NewGuid(),
            CheckName = checkName,
            CheckType = checkType,
            Status = status,
            Description = description,
            DurationMs = durationMs,
            PreviousStatus = previousStatus,
            CheckedAt = DateTimeOffset.UtcNow
        };
    }
}
