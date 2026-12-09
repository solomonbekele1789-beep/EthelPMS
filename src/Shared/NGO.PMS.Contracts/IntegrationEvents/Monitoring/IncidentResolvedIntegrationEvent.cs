namespace NGO.PMS.Contracts.IntegrationEvents.Monitoring;

public sealed record IncidentResolvedIntegrationEvent : IntegrationEvent
{
    public Guid IncidentId { get; init; }
    public int IncidentNumber { get; init; }
    public string Title { get; init; } = string.Empty;
    public IReadOnlyList<Guid> RecipientUserIds { get; init; } = [];
}
