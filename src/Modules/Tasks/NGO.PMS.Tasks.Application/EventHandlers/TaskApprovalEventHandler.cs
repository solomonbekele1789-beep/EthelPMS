using MediatR;
using NGO.PMS.Contracts.IntegrationEvents.Tasks;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Outbox;
using NGO.PMS.Tasks.Application.Abstractions;
using NGO.PMS.Tasks.Domain.Events;

namespace NGO.PMS.Tasks.Application.EventHandlers;

/// <summary>
/// Writes a TaskApprovalIntegrationEvent to the outbox on task approval actions.
/// Consumed by: Reporting (approval audit trail).
/// </summary>
public sealed class TaskApprovalEventHandler : INotificationHandler<TaskApprovalEvent>
{
    private readonly ITasksDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public TaskApprovalEventHandler(ITasksDbContext db, ICurrentUserService currentUser)
    {
        _db          = db;
        _currentUser = currentUser;
    }

    public async Task Handle(TaskApprovalEvent notification, CancellationToken ct)
    {
        var integrationEvent = new TaskApprovalIntegrationEvent
        {
            TaskId         = notification.TaskId,
            ApproverId     = notification.ApproverId,
            Action         = notification.Action.ToString(),
            OrganizationId = _currentUser.OrganizationId,
        };

        await _db.OutboxMessages.AddAsync(OutboxMessage.From(integrationEvent), ct);
    }
}
