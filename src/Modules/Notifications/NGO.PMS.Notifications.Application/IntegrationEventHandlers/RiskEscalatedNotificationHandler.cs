using MediatR;
using NGO.PMS.Contracts.IntegrationEvents.Risk;
using NGO.PMS.Notifications.Application.Abstractions;
using NGO.PMS.Notifications.Domain.Entities;
using NGO.PMS.Notifications.Domain.Enums;

namespace NGO.PMS.Notifications.Application.IntegrationEventHandlers;

/// <summary>
/// Consumes RiskEscalatedIntegrationEvent and alerts the risk owner (and optionally
/// the project manager) with a high-priority in-app notification.
/// </summary>
public sealed class RiskEscalatedNotificationHandler
    : INotificationHandler<RiskEscalatedIntegrationEvent>
{
    private readonly INotificationsDbContext _db;

    public RiskEscalatedNotificationHandler(INotificationsDbContext db) => _db = db;

    public async Task Handle(RiskEscalatedIntegrationEvent notification, CancellationToken ct)
    {
        // Guard: we need at least one recipient
        if (!notification.RiskOwnerId.HasValue || notification.RiskOwnerId == Guid.Empty)
            return;

        var riskTitle = string.IsNullOrWhiteSpace(notification.RiskTitle)
            ? "A risk"
            : $"Risk \"{notification.RiskTitle}\"";

        var body = $"{riskTitle} has been escalated. " +
                   $"Score changed from {notification.PreviousScore} to {notification.NewScore}. " +
                   "Immediate attention may be required.";

        var actionUrl = notification.ProjectId.HasValue
            ? $"/risk/risks/{notification.RiskId}?projectId={notification.ProjectId}"
            : $"/risk/risks/{notification.RiskId}";

        var ownerNotif = Notification.Create(
            recipientUserId: notification.RiskOwnerId.Value,
            eventType:       "risk.escalated",
            title:           "⚠ Risk Escalated",
            body:            body,
            channel:         NotificationChannel.InApp,
            priority:        NotificationPriority.High,
            actionUrl:       actionUrl,
            entityId:        notification.RiskId.ToString(),
            entityType:      "Risk");

        await _db.Notifications.AddAsync(ownerNotif, ct);
        await _db.SaveChangesAsync(ct);
    }
}
