namespace NGO.PMS.Monitoring.Application.DTOs;

public sealed class AffectedTenantDto
{
    public Guid TenantId { get; init; }
    public string TenantName { get; init; } = string.Empty;
    public int OccurrenceCount { get; init; }
}
