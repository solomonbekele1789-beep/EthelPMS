namespace NGO.PMS.Monitoring.Domain.Entities;

public class IncidentNote
{
    public Guid Id { get; private set; }
    public Guid IncidentId { get; private set; }
    public string Content { get; private set; } = string.Empty;
    public string CreatedBy { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }

    private IncidentNote() { }

    public static IncidentNote Create(Guid incidentId, string content, string createdBy)
    {
        return new IncidentNote
        {
            Id = Guid.NewGuid(),
            IncidentId = incidentId,
            Content = content,
            CreatedBy = createdBy,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }
}
