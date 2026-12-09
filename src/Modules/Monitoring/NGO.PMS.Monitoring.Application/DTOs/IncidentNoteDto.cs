namespace NGO.PMS.Monitoring.Application.DTOs;

public sealed class IncidentNoteDto
{
    public Guid Id { get; init; }
    public string Content { get; init; } = string.Empty;
    public string CreatedBy { get; init; } = string.Empty;
    public DateTimeOffset CreatedAt { get; init; }
}
