using MediatR;
using NGO.PMS.Contracts.IntegrationEvents.Projects;
using NGO.PMS.Projects.Domain.Events;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Outbox;

namespace NGO.PMS.Projects.Application.Projects.EventHandlers;

/// <summary>
/// Writes a ProjectCreatedIntegrationEvent to the outbox when a project is created.
/// Runs inside the same EF transaction (SavingChangesAsync), so both the entity
/// and the outbox message are committed atomically.
/// Consumed by: Planning, FundAccounting, Notifications.
/// </summary>
public sealed class ProjectCreatedEventHandler : INotificationHandler<ProjectCreatedEvent>
{
    private readonly IProjectsDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public ProjectCreatedEventHandler(IProjectsDbContext db, ICurrentUserService currentUser)
    {
        _db          = db;
        _currentUser = currentUser;
    }

    public async Task Handle(ProjectCreatedEvent notification, CancellationToken ct)
    {
        var integrationEvent = new ProjectCreatedIntegrationEvent
        {
            ProjectId       = notification.ProjectId,
            Code            = notification.Code,
            Name            = notification.Name,
            CreatedByUserId = _currentUser.UserId,
            OrganizationId  = _currentUser.OrganizationId,
        };

        await _db.OutboxMessages.AddAsync(OutboxMessage.From(integrationEvent), ct);
    }
}
