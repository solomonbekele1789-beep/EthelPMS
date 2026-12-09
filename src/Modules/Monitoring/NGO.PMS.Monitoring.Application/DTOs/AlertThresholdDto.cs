namespace NGO.PMS.Monitoring.Application.DTOs;

public sealed class AlertThresholdDto
{
    public Guid Id { get; init; }
    public string MetricName { get; init; } = string.Empty;
    public decimal WarningThreshold { get; init; }
    public decimal CriticalThreshold { get; init; }
    public int EvaluationWindowMinutes { get; init; }
    public int ConsecutiveBreachesForIncident { get; init; }
    public int ConsecutiveBreachesCurrent { get; init; }
    public bool IsEnabled { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
}
