using MediatR;
using NGO.PMS.Contracts.IntegrationEvents.Identity;
using NGO.PMS.Notifications.Application.Abstractions;
using NGO.PMS.Notifications.Domain.Entities;
using NGO.PMS.Notifications.Domain.Enums;

namespace NGO.PMS.Notifications.Application.IntegrationEventHandlers;

/// <summary>
/// Consumes UserCreatedIntegrationEvent and creates a welcome in-app notification
/// for the new user so they receive a greeting on their first login.
/// </summary>
public sealed class UserCreatedNotificationHandler
    : INotificationHandler<UserCreatedIntegrationEvent>
{
    private readonly INotificationsDbContext _db;

    public UserCreatedNotificationHandler(INotificationsDbContext db) => _db = db;

    public async Task Handle(UserCreatedIntegrationEvent notification, CancellationToken ct)
    {
        var notif = Notification.Create(
            recipientUserId: notification.UserId,
            eventType:       "user.created",
            title:           "Welcome to EthelPMS",
            body:            $"Hello {notification.FirstName}, your account has been created. Get started by exploring your dashboard.",
            channel:         NotificationChannel.InApp,
            priority:        NotificationPriority.Normal,
            actionUrl:       "/dashboard",
            entityId:        notification.UserId.ToString(),
            entityType:      "User");

        await _db.Notifications.AddAsync(notif, ct);
        await _db.SaveChangesAsync(ct);
    }
}
