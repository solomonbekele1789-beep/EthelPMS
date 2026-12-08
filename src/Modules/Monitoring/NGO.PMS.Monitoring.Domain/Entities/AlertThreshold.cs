namespace NGO.PMS.Monitoring.Domain.Entities;

public class AlertThreshold
{
    public Guid Id { get; private set; }
    public string MetricName { get; private set; } = string.Empty;
    public decimal WarningThreshold { get; private set; }
    public decimal CriticalThreshold { get; private set; }
    public int EvaluationWindowMinutes { get; private set; }
    public int ConsecutiveBreachesForIncident { get; private set; }
    public int ConsecutiveBreachesCurrent { get; private set; }
    public bool IsEnabled { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private AlertThreshold() { }

    public void Update(
        decimal warningThreshold,
        decimal criticalThreshold,
        int evaluationWindowMinutes,
        int consecutiveBreachesForIncident,
        bool isEnabled)
    {
        WarningThreshold = warningThreshold;
        CriticalThreshold = criticalThreshold;
        EvaluationWindowMinutes = evaluationWindowMinutes;
        ConsecutiveBreachesForIncident = consecutiveBreachesForIncident;
        IsEnabled = isEnabled;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void RecordBreach() => ConsecutiveBreachesCurrent++;
    public void ResetBreaches() => ConsecutiveBreachesCurrent = 0;
}
