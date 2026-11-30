using MediatR;
using NGO.PMS.Contracts.IntegrationEvents.Risk;
using NGO.PMS.Risk.Application.Abstractions;
using NGO.PMS.Risk.Domain.Events;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Outbox;

namespace NGO.PMS.Risk.Application.Risks.EventHandlers;

/// <summary>
/// Writes a RiskIdentifiedIntegrationEvent to the outbox when a new risk is logged.
/// Consumed by: Reporting (risk summary), Projects (project risk status).
/// </summary>
public sealed class RiskIdentifiedEventHandler : INotificationHandler<RiskIdentifiedEvent>
{
    private readonly IRiskDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public RiskIdentifiedEventHandler(IRiskDbContext db, ICurrentUserService currentUser)
    {
        _db          = db;
        _currentUser = currentUser;
    }

    public async Task Handle(RiskIdentifiedEvent notification, CancellationToken ct)
    {
        var integrationEvent = new RiskIdentifiedIntegrationEvent
        {
            RiskId         = notification.RiskId,
            ProjectId      = notification.ProjectId,
            RiskScore      = notification.RiskScore,
            OrganizationId = _currentUser.OrganizationId,
        };

        await _db.OutboxMessages.AddAsync(OutboxMessage.From(integrationEvent), ct);
    }
}
