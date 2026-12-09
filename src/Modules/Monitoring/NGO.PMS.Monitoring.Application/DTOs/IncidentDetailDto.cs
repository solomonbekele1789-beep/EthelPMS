namespace NGO.PMS.Monitoring.Application.DTOs;

public sealed class IncidentDetailDto : IncidentSummaryDto
{
    public string? AffectedEndpoint { get; init; }
    public string? PrimaryErrorCode { get; init; }
    public string? PrimaryExceptionType { get; init; }
    public string? ErrorDescription { get; init; }
    public string? SuspectedRootCause { get; init; }
    public string? EmergencyRecommendation { get; init; }
    public string? PermanentRecommendation { get; init; }
    public DateTimeOffset? ResolvedAt { get; init; }
    public Guid? AssignedTo { get; init; }
    public DateTimeOffset? AcknowledgedAt { get; init; }
    public string Fingerprint { get; init; } = string.Empty;
    public Guid? OrganizationId { get; init; }
    public List<IncidentOccurrenceDto> Occurrences { get; init; } = [];
    public List<IncidentNoteDto> Notes { get; init; } = [];
    public List<AffectedTenantDto> AffectedTenants { get; init; } = [];
    public string? StackTrace { get; init; }
}
