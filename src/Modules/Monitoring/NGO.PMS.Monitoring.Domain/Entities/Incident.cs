using NGO.PMS.Monitoring.Domain.Enums;
using NGO.PMS.Monitoring.Domain.Events;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Monitoring.Domain.Entities;

public class Incident
{
    public Guid Id { get; private set; }
    public int IncidentNumber { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public IncidentScope Scope { get; private set; }
    public IncidentSeverity Severity { get; private set; }
    public IncidentStatus Status { get; private set; }
    public string Category { get; private set; } = string.Empty;
    public string? AffectedModule { get; private set; }
    public string? AffectedEndpoint { get; private set; }
    public string? PrimaryErrorCode { get; private set; }
    public string? PrimaryExceptionType { get; private set; }
    public string? ErrorDescription { get; private set; }
    public string? SuspectedRootCause { get; private set; }
    public string? EmergencyRecommendation { get; private set; }
    public string? PermanentRecommendation { get; private set; }
    public DateTimeOffset FirstOccurrenceAt { get; private set; }
    public DateTimeOffset LastOccurrenceAt { get; private set; }
    public DateTimeOffset? ResolvedAt { get; private set; }
    public int OccurrenceCount { get; private set; }
    public int AffectedTenantCount { get; private set; }
    public Guid? AssignedTo { get; private set; }
    public DateTimeOffset? AcknowledgedAt { get; private set; }
    public string Fingerprint { get; private set; } = string.Empty;
    public Guid? OrganizationId { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset UpdatedAt { get; private set; }

    private readonly List<IncidentOccurrence> _occurrences = [];
    private readonly List<IncidentNote> _notes = [];
    public IReadOnlyCollection<IncidentOccurrence> Occurrences => _occurrences.AsReadOnly();
    public IReadOnlyCollection<IncidentNote> Notes => _notes.AsReadOnly();

    private readonly List<IDomainEvent> _domainEvents = [];
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();
    public void ClearDomainEvents() => _domainEvents.Clear();

    private Incident() { }

    public static Incident Create(
        string title,
        IncidentScope scope,
        IncidentSeverity severity,
        string category,
        string fingerprint,
        string? module,
        string? endpoint,
        string? exceptionType,
        string? errorCode,
        string? description,
        string? rootCause,
        string? emergencyFix,
        string? permanentFix,
        DateTimeOffset firstOccurrence,
        Guid? organizationId)
    {
        var incident = new Incident
        {
            Id = Guid.NewGuid(),
            Title = title,
            Scope = scope,
            Severity = severity,
            Status = IncidentStatus.New,
            Category = category,
            Fingerprint = fingerprint,
            AffectedModule = module,
            AffectedEndpoint = endpoint,
            PrimaryExceptionType = exceptionType,
            PrimaryErrorCode = errorCode,
            ErrorDescription = description,
            SuspectedRootCause = rootCause,
            EmergencyRecommendation = emergencyFix,
            PermanentRecommendation = permanentFix,
            FirstOccurrenceAt = firstOccurrence,
            LastOccurrenceAt = firstOccurrence,
            OccurrenceCount = 1,
            AffectedTenantCount = 0,
            OrganizationId = organizationId,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        incident._domainEvents.Add(new IncidentCreatedDomainEvent(
            incident.Id, incident.IncidentNumber, incident.Title,
            incident.Scope, incident.Severity, incident.AffectedTenantCount));

        if (severity == IncidentSeverity.Critical || scope == IncidentScope.Platform)
        {
            incident._domainEvents.Add(new CriticalIncidentDetectedDomainEvent(
                incident.Id, incident.IncidentNumber, incident.Title,
                incident.Scope, incident.Severity, incident.AffectedTenantCount));
        }

        return incident;
    }

    public void Acknowledge()
    {
        if (Status == IncidentStatus.Resolved)
            throw new InvalidOperationException("Cannot acknowledge a resolved incident.");
        Status = IncidentStatus.Acknowledged;
        AcknowledgedAt = DateTimeOffset.UtcNow;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Assign(Guid userId)
    {
        AssignedTo = userId;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void StartInvestigation()
    {
        Status = IncidentStatus.Investigating;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Resolve()
    {
        var now = DateTimeOffset.UtcNow;
        Status = IncidentStatus.Resolved;
        ResolvedAt = now;
        UpdatedAt = now;
        _domainEvents.Add(new IncidentResolvedDomainEvent(Id, IncidentNumber, Title, now));
    }

    public void Reopen()
    {
        Status = IncidentStatus.Reopened;
        ResolvedAt = null;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void RecordOccurrence(SystemEvent evt, int distinctTenantCount)
    {
        _occurrences.Add(IncidentOccurrence.Create(Id, evt.Id, evt.TenantId, evt.OccurredAt));
        OccurrenceCount++;
        AffectedTenantCount = distinctTenantCount;
        LastOccurrenceAt = evt.OccurredAt;
        UpdatedAt = DateTimeOffset.UtcNow;
        if (Status == IncidentStatus.Resolved)
            Reopen();
    }

    public void AddNote(string content, string createdBy)
        => _notes.Add(IncidentNote.Create(Id, content, createdBy));
}
