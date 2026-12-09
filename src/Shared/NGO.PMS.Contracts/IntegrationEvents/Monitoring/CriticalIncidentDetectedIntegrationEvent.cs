namespace NGO.PMS.Contracts.IntegrationEvents.Monitoring;

public sealed record CriticalIncidentDetectedIntegrationEvent : IntegrationEvent
{
    public Guid IncidentId { get; init; }
    public int IncidentNumber { get; init; }
    public string Title { get; init; } = string.Empty;
    public string Severity { get; init; } = string.Empty;
    public string Scope { get; init; } = string.Empty;
    public int AffectedTenantCount { get; init; }
    public IReadOnlyList<Guid> RecipientUserIds { get; init; } = [];
}
