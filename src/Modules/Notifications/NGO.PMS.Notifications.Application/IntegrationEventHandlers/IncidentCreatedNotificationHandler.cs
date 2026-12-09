using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Contracts.IntegrationEvents.Monitoring;
using NGO.PMS.Notifications.Application.Abstractions;
using NGO.PMS.Notifications.Domain.Entities;
using NGO.PMS.Notifications.Domain.Enums;

namespace NGO.PMS.Notifications.Application.IntegrationEventHandlers;

/// <summary>
/// Consumes IncidentCreatedIntegrationEvent and notifies SuperAdmin users.
/// Suppresses duplicate notifications for the same open incident within 15 minutes.
/// </summary>
public sealed class IncidentCreatedNotificationHandler
    : INotificationHandler<IncidentCreatedIntegrationEvent>
{
    private static readonly TimeSpan DeduplicationWindow = TimeSpan.FromMinutes(15);
    private readonly INotificationsDbContext _db;

    public IncidentCreatedNotificationHandler(INotificationsDbContext db) => _db = db;

    public async Task Handle(IncidentCreatedIntegrationEvent notification, CancellationToken ct)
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
                n.EventType == MonitoringNotificationTemplates.IncidentCreated &&
                n.CreatedAt >= cutoff, ct);

        if (alreadySentRecently)
            return;

        var title = MonitoringNotificationTemplates.IncidentCreatedTitleTemplate
            .Replace("{severity}", notification.Severity)
            .Replace("{title}", notification.Title);

        var body = $"Incident INC-{notification.IncidentNumber:D4} ({notification.Scope}) " +
                   $"detected with severity {notification.Severity}. " +
                   $"Affected tenants: {notification.AffectedTenantCount}.";

        var priority = string.Equals(notification.Severity, "High", StringComparison.OrdinalIgnoreCase)
            ? NotificationPriority.High
            : NotificationPriority.Normal;

        var actionUrl = $"/system-health/incidents/{notification.IncidentId}";

        foreach (var recipientId in notification.RecipientUserIds.Distinct())
        {
            if (recipientId == Guid.Empty) continue;

            var item = Notification.Create(
                recipientUserId: recipientId,
                eventType: MonitoringNotificationTemplates.IncidentCreated,
                title: title,
                body: body,
                channel: NotificationChannel.InApp,
                priority: priority,
                actionUrl: actionUrl,
                entityId: entityId,
                entityType: "Incident");

            await _db.Notifications.AddAsync(item, ct);
        }

        await _db.SaveChangesAsync(ct);
    }
}
