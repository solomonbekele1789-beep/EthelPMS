namespace NGO.PMS.Monitoring.Domain.Entities;

public class IncidentOccurrence
{
    public Guid Id { get; private set; }
    public Guid IncidentId { get; private set; }
    public Guid SystemEventId { get; private set; }
    public Guid? TenantId { get; private set; }
    public DateTimeOffset OccurredAt { get; private set; }

    private IncidentOccurrence() { }

    public static IncidentOccurrence Create(
        Guid incidentId,
        Guid systemEventId,
        Guid? tenantId,
        DateTimeOffset occurredAt)
    {
        return new IncidentOccurrence
        {
            Id = Guid.NewGuid(),
            IncidentId = incidentId,
            SystemEventId = systemEventId,
            TenantId = tenantId,
            OccurredAt = occurredAt
        };
    }
}
