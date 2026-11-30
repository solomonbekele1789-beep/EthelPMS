using MediatR;
using NGO.PMS.Contracts.IntegrationEvents.Projects;
using NGO.PMS.Notifications.Application.Abstractions;
using NGO.PMS.Notifications.Domain.Entities;
using NGO.PMS.Notifications.Domain.Enums;

namespace NGO.PMS.Notifications.Application.IntegrationEventHandlers;

/// <summary>
/// Consumes ProjectApprovedIntegrationEvent and sends an in-app confirmation
/// to the approver.
///
/// NOTE: Broadcasting to all project team members would require a
/// ProjectMemberListIntegrationEvent pattern (team IDs embedded in the event).
/// That is deferred to a future phase — for now only the approver is notified.
/// </summary>
public sealed class ProjectApprovedNotificationHandler
    : INotificationHandler<ProjectApprovedIntegrationEvent>
{
    private readonly INotificationsDbContext _db;

    public ProjectApprovedNotificationHandler(INotificationsDbContext db) => _db = db;

    public async Task Handle(ProjectApprovedIntegrationEvent notification, CancellationToken ct)
    {
        if (notification.ApprovedByUserId == Guid.Empty)
            return;

        var notif = Notification.Create(
            recipientUserId: notification.ApprovedByUserId,
            eventType:       "project.approved",
            title:           "Project Approved Successfully",
            body:            $"Project \"{notification.Name}\" ({notification.Code}) has been approved. " +
                             "A draft budget has been created in Fund Accounting.",
            channel:         NotificationChannel.InApp,
            priority:        NotificationPriority.Normal,
            actionUrl:       $"/projects/{notification.ProjectId}",
            entityId:        notification.ProjectId.ToString(),
            entityType:      "Project");

        await _db.Notifications.AddAsync(notif, ct);
        await _db.SaveChangesAsync(ct);
    }
}
