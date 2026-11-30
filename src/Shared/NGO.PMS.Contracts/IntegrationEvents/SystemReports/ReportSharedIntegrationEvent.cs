using NGO.PMS.Contracts.IntegrationEvents;

namespace NGO.PMS.Contracts.IntegrationEvents.SystemReports;

/// <summary>
/// Published when a generated report is shared with one or more users.
/// Consumed by: Notifications (creates an in-app notification for each recipient).
/// </summary>
public sealed record ReportSharedIntegrationEvent : IntegrationEvent
{
    public Guid GeneratedReportId { get; init; }
    public string ReportTitle { get; init; } = string.Empty;
    public List<Guid> RecipientUserIds { get; init; } = [];
    public Guid SharedByUserId { get; init; }
}
