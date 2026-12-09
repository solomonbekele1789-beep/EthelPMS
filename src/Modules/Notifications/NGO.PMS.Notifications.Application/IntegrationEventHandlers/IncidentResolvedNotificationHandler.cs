using MediatR;
using NGO.PMS.Contracts.IntegrationEvents.Monitoring;
using NGO.PMS.Notifications.Application.Abstractions;
using NGO.PMS.Notifications.Domain.Entities;
using NGO.PMS.Notifications.Domain.Enums;

namespace NGO.PMS.Notifications.Application.IntegrationEventHandlers;

/// <summary>
/// Consumes IncidentResolvedIntegrationEvent and notifies SuperAdmin users.
/// </summary>
public sealed class IncidentResolvedNotificationHandler
    : INotificationHandler<IncidentResolvedIntegrationEvent>
{
    private readonly INotificationsDbContext _db;

    public IncidentResolvedNotificationHandler(INotificationsDbContext db) => _db = db;

    public async Task Handle(IncidentResolvedIntegrationEvent notification, CancellationToken ct)
    {
        if (notification.RecipientUserIds.Count == 0)
            return;

        var incidentNumber = $"INC-{notification.IncidentNumber:D4}";
        var title = MonitoringNotificationTemplates.IncidentResolvedTitleTemplate
            .Replace("{incidentNumber}", incidentNumber);

        var body = $"Incident {incidentNumber} ('{notification.Title}') has been marked as resolved.";
        var actionUrl = $"/system-health/incidents/{notification.IncidentId}";
        var entityId = notification.IncidentId.ToString();

        foreach (var recipientId in notification.RecipientUserIds.Distinct())
        {
            if (recipientId == Guid.Empty) continue;

            var item = Notification.Create(
                recipientUserId: recipientId,
                eventType: MonitoringNotificationTemplates.IncidentResolved,
                title: title,
                body: body,
                channel: NotificationChannel.InApp,
                priority: NotificationPriority.Normal,
                actionUrl: actionUrl,
                entityId: entityId,
                entityType: "Incident");

            await _db.Notifications.AddAsync(item, ct);
        }

        await _db.SaveChangesAsync(ct);
    }
}
