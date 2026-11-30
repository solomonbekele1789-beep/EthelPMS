using MediatR;
using NGO.PMS.Contracts.IntegrationEvents.Identity;
using NGO.PMS.Identity.Domain.Events;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Outbox;

namespace NGO.PMS.Identity.Application.Users.EventHandlers;

/// <summary>
/// Writes a UserCreatedIntegrationEvent to the outbox when a new user is provisioned.
/// All needed data is carried in the domain event, so no extra DB round-trip is required.
/// Consumed by: Notifications (set up notification preferences),
/// Tasks (default task assignments).
/// </summary>
public sealed class UserCreatedEventHandler : INotificationHandler<UserCreatedEvent>
{
    private readonly IIdentityDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public UserCreatedEventHandler(IIdentityDbContext db, ICurrentUserService currentUser)
    {
        _db          = db;
        _currentUser = currentUser;
    }

    public async Task Handle(UserCreatedEvent notification, CancellationToken ct)
    {
        var integrationEvent = new UserCreatedIntegrationEvent
        {
            UserId         = notification.UserId,
            Email          = notification.Email,
            FirstName      = notification.FirstName,
            LastName       = notification.LastName,
            OrganizationId = _currentUser.OrganizationId,
        };

        await _db.OutboxMessages.AddAsync(OutboxMessage.From(integrationEvent), ct);
    }
}
