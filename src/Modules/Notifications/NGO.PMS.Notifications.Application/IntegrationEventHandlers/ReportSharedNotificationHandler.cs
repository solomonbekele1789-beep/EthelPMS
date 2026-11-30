using MediatR;
using NGO.PMS.Contracts.IntegrationEvents.SystemReports;
using NGO.PMS.Notifications.Application.Abstractions;
using NGO.PMS.Notifications.Domain.Entities;
using NGO.PMS.Notifications.Domain.Enums;

namespace NGO.PMS.Notifications.Application.IntegrationEventHandlers;

/// <summary>
/// Consumes ReportSharedIntegrationEvent and creates an in-app notification
/// for each recipient so they can open the shared report from the notifications panel.
/// </summary>
public sealed class ReportSharedNotificationHandler : INotificationHandler<ReportSharedIntegrationEvent>
{
    private readonly INotificationsDbContext _db;

    public ReportSharedNotificationHandler(INotificationsDbContext db) => _db = db;

    public async Task Handle(ReportSharedIntegrationEvent notification, CancellationToken ct)
    {
        if (notification.RecipientUserIds is null || notification.RecipientUserIds.Count == 0)
            return;

        foreach (var recipientId in notification.RecipientUserIds)
        {
            var notif = Notification.Create(
                recipientUserId:  recipientId,
                eventType:        "report.shared",
                title:            "Report Shared With You",
                body:             $"A report titled \"{notification.ReportTitle}\" has been shared with you.",
                channel:          NotificationChannel.InApp,
                priority:         NotificationPriority.Normal,
                actionUrl:        $"/reports/{notification.GeneratedReportId}",
                entityId:         notification.GeneratedReportId.ToString(),
                entityType:       "GeneratedReport");

            await _db.Notifications.AddAsync(notif, ct);
        }

        await _db.SaveChangesAsync(ct);
    }
}
