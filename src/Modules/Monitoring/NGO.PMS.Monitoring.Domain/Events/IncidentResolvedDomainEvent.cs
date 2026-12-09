using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Monitoring.Domain.Events;

public sealed record IncidentResolvedDomainEvent(
    Guid IncidentId,
    int IncidentNumber,
    string Title,
    DateTimeOffset ResolvedAt) : IDomainEvent;
