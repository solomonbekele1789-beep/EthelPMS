using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Contracts.IntegrationEvents.Monitoring;
using NGO.PMS.Notifications.Application.Abstractions;
using NGO.PMS.Notifications.Domain.Entities;
using NGO.PMS.Notifications.Domain.Enums;

namespace NGO.PMS.Notifications.Application.IntegrationEventHandlers;

/// <summary>
/// Consumes CriticalIncidentDetectedIntegrationEvent and dispatches an urgent in-app notification
/// to SuperAdmin users with 15-minute deduplication per incident.
/// </summary>
public sealed class CriticalIncidentNotificationHandler
    : INotificationHandler<CriticalIncidentDetectedIntegrationEvent>
{
    private static readonly TimeSpan DeduplicationWindow = TimeSpan.FromMinutes(15);
    private readonly INotificationsDbContext _db;

    public CriticalIncidentNotificationHandler(INotificationsDbContext db) => _db = db;

    public async Task Handle(CriticalIncidentDetectedIntegrationEvent notification, CancellationToken ct)
    {
        if (notification.RecipientUserIds.Count == 0)
            return;

        var entityId = notification.IncidentId.ToString();
        var cutoff = DateTimeOffset.UtcNow.Subtract(DeduplicationWindow);

        var alreadySentRecently = await _db.Notifications
            .AsNoTracking()
            .AnyAsync(n =>
                n.EntityType == "Incident" &&
                n.EntityId == entityId &&
                n.EventType == MonitoringNotificationTemplates.IncidentCritical &&
                n.CreatedAt >= cutoff, ct);

        if (alreadySentRecently)
            return;

        var title = MonitoringNotificationTemplates.IncidentCriticalTitleTemplate
            .Replace("{title}", notification.Title)
            .Replace("{affectedTenantCount}", notification.AffectedTenantCount.ToString());

        var body = $"Incident INC-{notification.IncidentNumber:D4} ({notification.Scope}, {notification.Severity}) " +
                   $"requires immediate attention. {notification.AffectedTenantCount} tenant(s) affected.";

        var actionUrl = $"/system-health/incidents/{notification.IncidentId}";

        foreach (var recipientId in notification.RecipientUserIds.Distinct())
        {
            if (recipientId == Guid.Empty) continue;

            var item = Notification.Create(
                recipientUserId: recipientId,
                eventType: MonitoringNotificationTemplates.IncidentCritical,
                title: title,
                body: body,
                channel: NotificationChannel.InApp,
                priority: NotificationPriority.Urgent,
                actionUrl: actionUrl,
                entityId: entityId,
                entityType: "Incident");

            await _db.Notifications.AddAsync(item, ct);
        }

        await _db.SaveChangesAsync(ct);
    }
}
