namespace NGO.PMS.Monitoring.Application.DTOs;

public sealed class TenantHealthDto
{
    public Guid TenantId { get; init; }
    public string TenantName { get; init; } = string.Empty;
    public string Plan { get; init; } = string.Empty;
    public string Status { get; init; } = "Healthy";
    public int ActiveIncidentCount { get; init; }
    public DateTimeOffset? LastActivityAt { get; init; }
}
