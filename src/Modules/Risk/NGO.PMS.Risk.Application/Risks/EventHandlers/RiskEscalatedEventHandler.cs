using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Contracts.IntegrationEvents.Risk;
using NGO.PMS.Risk.Application.Abstractions;
using NGO.PMS.Risk.Domain.Events;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Outbox;

namespace NGO.PMS.Risk.Application.Risks.EventHandlers;

/// <summary>
/// Writes a RiskEscalatedIntegrationEvent to the outbox when a risk score increases.
/// Consumed by: Notifications (alert project manager), Reporting (escalation log).
/// </summary>
public sealed class RiskEscalatedEventHandler : INotificationHandler<RiskEscalatedEvent>
{
    private readonly IRiskDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public RiskEscalatedEventHandler(IRiskDbContext db, ICurrentUserService currentUser)
    {
        _db          = db;
        _currentUser = currentUser;
    }

    public async Task Handle(RiskEscalatedEvent notification, CancellationToken ct)
    {
        // Look up the risk to enrich the integration event with title, project, owner.
        var risk = await _db.Risks
            .AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == notification.RiskId, ct);

        var integrationEvent = new RiskEscalatedIntegrationEvent
        {
            RiskId         = notification.RiskId,
            RiskTitle      = risk?.Title ?? string.Empty,
            ProjectId      = risk?.ProjectId,
            RiskOwnerId    = risk?.OwnerUserId,
            OrganizationId = risk?.OrganizationId ?? _currentUser.OrganizationId,
            PreviousScore  = notification.PreviousScore,
            NewScore       = notification.NewScore,
        };

        await _db.OutboxMessages.AddAsync(OutboxMessage.From(integrationEvent), ct);
    }
}
