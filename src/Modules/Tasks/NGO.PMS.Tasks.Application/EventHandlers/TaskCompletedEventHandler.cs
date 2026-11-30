using MediatR;
using NGO.PMS.Contracts.IntegrationEvents.Tasks;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Outbox;
using NGO.PMS.Tasks.Application.Abstractions;
using NGO.PMS.Tasks.Domain.Events;

namespace NGO.PMS.Tasks.Application.EventHandlers;

/// <summary>
/// Writes a TaskCompletedIntegrationEvent to the outbox when a task is completed.
/// Consumed by: Reporting (project progress metrics), MEAL (activity tracking).
/// </summary>
public sealed class TaskCompletedEventHandler : INotificationHandler<TaskCompletedEvent>
{
    private readonly ITasksDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public TaskCompletedEventHandler(ITasksDbContext db, ICurrentUserService currentUser)
    {
        _db          = db;
        _currentUser = currentUser;
    }

    public async Task Handle(TaskCompletedEvent notification, CancellationToken ct)
    {
        var integrationEvent = new TaskCompletedIntegrationEvent
        {
            TaskId         = notification.TaskId,
            ProjectId      = notification.ProjectId,
            OrganizationId = _currentUser.OrganizationId,
        };

        await _db.OutboxMessages.AddAsync(OutboxMessage.From(integrationEvent), ct);
    }
}
