using MediatR;
using NGO.PMS.Contracts.IntegrationEvents.Tasks;
using NGO.PMS.Notifications.Application.Abstractions;
using NGO.PMS.Notifications.Domain.Entities;
using NGO.PMS.Notifications.Domain.Enums;

namespace NGO.PMS.Notifications.Application.IntegrationEventHandlers;

/// <summary>
/// Consumes TaskAssignedIntegrationEvent and creates an in-app notification
/// for the assignee so they see the new task immediately in the notifications panel.
/// </summary>
public sealed class TaskAssignedNotificationHandler
    : INotificationHandler<TaskAssignedIntegrationEvent>
{
    private readonly INotificationsDbContext _db;

    public TaskAssignedNotificationHandler(INotificationsDbContext db) => _db = db;

    public async Task Handle(TaskAssignedIntegrationEvent notification, CancellationToken ct)
    {
        var notif = Notification.Create(
            recipientUserId: notification.AssignedToUserId,
            eventType:       "task.assigned",
            title:           "Task Assigned to You",
            body:            $"You have been assigned the task: \"{notification.TaskTitle}\".",
            channel:         NotificationChannel.InApp,
            priority:        NotificationPriority.Normal,
            actionUrl:       $"/tasks/{notification.TaskId}",
            entityId:        notification.TaskId.ToString(),
            entityType:      "TaskItem");

        await _db.Notifications.AddAsync(notif, ct);
        await _db.SaveChangesAsync(ct);
    }
}
