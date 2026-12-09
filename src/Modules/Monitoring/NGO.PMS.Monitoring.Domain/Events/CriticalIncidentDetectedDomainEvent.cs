using NGO.PMS.Monitoring.Domain.Enums;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Monitoring.Domain.Events;

public sealed record CriticalIncidentDetectedDomainEvent(
    Guid IncidentId,
    int IncidentNumber,
    string Title,
    IncidentScope Scope,
    IncidentSeverity Severity,
    int AffectedTenantCount) : IDomainEvent;
