using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Contracts.IntegrationEvents.Projects;
using NGO.PMS.Projects.Domain.Events;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Outbox;

namespace NGO.PMS.Projects.Application.Projects.EventHandlers;

/// <summary>
/// Writes a ProjectApprovedIntegrationEvent to the outbox when a project is approved.
/// Consumed by: Planning (unlock annual plan), FundAccounting (activate budget),
/// Notifications (notify team), Documents (create project folder).
/// </summary>
public sealed class ProjectApprovedEventHandler : INotificationHandler<ProjectApprovedEvent>
{
    private readonly IProjectsDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public ProjectApprovedEventHandler(IProjectsDbContext db, ICurrentUserService currentUser)
    {
        _db          = db;
        _currentUser = currentUser;
    }

    public async Task Handle(ProjectApprovedEvent notification, CancellationToken ct)
    {
        // Fetch project details needed by consumers (budget, dates)
        var project = await _db.Projects
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == notification.ProjectId, ct);

        if (project is null) return;

        var integrationEvent = new ProjectApprovedIntegrationEvent
        {
            ProjectId        = notification.ProjectId,
            Code             = project.Code,
            Name             = project.Name,
            ApprovedByUserId = notification.ApprovedBy,
            TotalBudget      = project.TotalBudget,
            StartDate        = project.StartDate,
            EndDate          = project.EndDate,
            OrganizationId   = _currentUser.OrganizationId,
        };

        await _db.OutboxMessages.AddAsync(OutboxMessage.From(integrationEvent), ct);
    }
}
