using MediatR;
using NGO.PMS.Contracts.IntegrationEvents.Tasks;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Outbox;
using NGO.PMS.Tasks.Application.Abstractions;
using NGO.PMS.Tasks.Domain.Events;

namespace NGO.PMS.Tasks.Application.EventHandlers;

/// <summary>
/// Writes a TaskAssignedIntegrationEvent to the outbox when a task is assigned.
/// Consumed by: Notifications (send in-app alert to assignee).
/// </summary>
public sealed class TaskAssignedEventHandler : INotificationHandler<TaskAssignedEvent>
{
    private readonly ITasksDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public TaskAssignedEventHandler(ITasksDbContext db, ICurrentUserService currentUser)
    {
        _db          = db;
        _currentUser = currentUser;
    }

    public async Task Handle(TaskAssignedEvent notification, CancellationToken ct)
    {
        var integrationEvent = new TaskAssignedIntegrationEvent
        {
            TaskId           = notification.TaskId,
            ProjectId        = notification.ProjectId,
            TaskTitle        = notification.TaskTitle,
            AssignedToUserId = notification.AssignedToUserId,
            AssignedToName   = notification.AssignedToName,
            OrganizationId   = _currentUser.OrganizationId,
        };

        await _db.OutboxMessages.AddAsync(OutboxMessage.From(integrationEvent), ct);
    }
}
