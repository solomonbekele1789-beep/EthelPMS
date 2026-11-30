using MediatR;
using NGO.PMS.Contracts.IntegrationEvents.Identity;
using NGO.PMS.Identity.Domain.Events;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Outbox;

namespace NGO.PMS.Identity.Application.Users.EventHandlers;

/// <summary>
/// Writes a UserDeactivatedIntegrationEvent to the outbox when a user is deactivated.
/// Consumed by: Tasks (reassign open tasks), Notifications (suppress future notifications),
/// Chat (revoke access to rooms).
/// </summary>
public sealed class UserDeactivatedEventHandler : INotificationHandler<UserDeactivatedEvent>
{
    private readonly IIdentityDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public UserDeactivatedEventHandler(IIdentityDbContext db, ICurrentUserService currentUser)
    {
        _db          = db;
        _currentUser = currentUser;
    }

    public async Task Handle(UserDeactivatedEvent notification, CancellationToken ct)
    {
        var integrationEvent = new UserDeactivatedIntegrationEvent
        {
            UserId         = notification.UserId,
            Reason         = "User account deactivated by administrator.",
            OrganizationId = _currentUser.OrganizationId,
        };

        await _db.OutboxMessages.AddAsync(OutboxMessage.From(integrationEvent), ct);
    }
}
