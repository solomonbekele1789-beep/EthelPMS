using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Contracts.IntegrationEvents.Projects;
using NGO.PMS.Projects.Domain.Events;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Outbox;

namespace NGO.PMS.Projects.Application.Projects.EventHandlers;

/// <summary>
/// Writes a ProjectClosedIntegrationEvent to the outbox when a project is closed.
/// Consumed by: Planning (archive plans), FundAccounting (close budget lines),
/// Tasks (close remaining tasks), Notifications (notify team).
/// </summary>
public sealed class ProjectClosedEventHandler : INotificationHandler<ProjectClosedEvent>
{
    private readonly IProjectsDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public ProjectClosedEventHandler(IProjectsDbContext db, ICurrentUserService currentUser)
    {
        _db          = db;
        _currentUser = currentUser;
    }

    public async Task Handle(ProjectClosedEvent notification, CancellationToken ct)
    {
        var project = await _db.Projects
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == notification.ProjectId, ct);

        var integrationEvent = new ProjectClosedIntegrationEvent
        {
            ProjectId      = notification.ProjectId,
            Code           = project?.Code ?? string.Empty,
            ClosedByUserId = notification.ClosedBy,
            Reason         = notification.Reason,
            IsCancellation = false,
            OrganizationId = _currentUser.OrganizationId,
        };

        await _db.OutboxMessages.AddAsync(OutboxMessage.From(integrationEvent), ct);
    }
}
