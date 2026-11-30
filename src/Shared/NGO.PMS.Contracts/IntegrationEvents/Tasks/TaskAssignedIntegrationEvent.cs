using NGO.PMS.Contracts.IntegrationEvents;

namespace NGO.PMS.Contracts.IntegrationEvents.Tasks;

/// <summary>
/// Published when a task is assigned to a user.
/// Consumed by: Notifications (send in-app alert to assignee).
/// </summary>
public sealed record TaskAssignedIntegrationEvent : IntegrationEvent
{
    public Guid TaskId { get; init; }
    public Guid ProjectId { get; init; }
    public string TaskTitle { get; init; } = string.Empty;
    public Guid AssignedToUserId { get; init; }
    public string AssignedToName { get; init; } = string.Empty;
}
