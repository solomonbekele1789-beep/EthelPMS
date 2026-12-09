using NGO.PMS.Notifications.Application.Abstractions;
using NGO.PMS.Notifications.Domain.Entities;
using NGO.PMS.Notifications.Domain.Enums;

namespace NGO.PMS.Notifications.Infrastructure.Services;

/// <summary>
/// Production INotificationSender replacing LogNotificationSender stub.
/// Routes Email and SMS channels through NotificationRoutingEngine.
/// </summary>
public sealed class MultiChannelNotificationSender(
    INotificationDeliveryDispatcher dispatcher) : INotificationSender
{
    public async Task SendAsync(Notification notification, CancellationToken ct = default)
    {
        if (notification.Channel == NotificationChannel.InApp)
            return;

        await dispatcher.DispatchAsync(new ExternalNotificationRequest(
            TenantId: notification.TenantId == Guid.Empty ? null : notification.TenantId,
            NotificationId: notification.Id,
            RecipientUserId: notification.RecipientUserId,
            RecipientEmail: null,
            RecipientPhone: null,
            EventType: notification.EventType,
            Title: notification.Title,
            Body: notification.Body,
            SendEmail: notification.Channel == NotificationChannel.Email,
            SendSms: notification.Channel == NotificationChannel.Sms,
            IsUrgent: notification.Priority >= NotificationPriority.High), ct);
    }
}
