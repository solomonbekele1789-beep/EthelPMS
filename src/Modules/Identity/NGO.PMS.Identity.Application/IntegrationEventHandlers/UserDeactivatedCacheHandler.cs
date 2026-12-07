using MediatR;
using NGO.PMS.Identity.Domain.Events;
using NGO.PMS.SharedKernel.Authorization;

namespace NGO.PMS.Identity.Application.IntegrationEventHandlers;

/// <summary>
/// Invalidates cached permissions for a user the moment they are deactivated,
/// preventing a 5-minute window where a deactivated user could still pass auth checks.
/// </summary>
public sealed class UserDeactivatedCacheHandler : INotificationHandler<UserDeactivatedEvent>
{
    private readonly IPermissionService _permissions;

    public UserDeactivatedCacheHandler(IPermissionService permissions)
        => _permissions = permissions;

    public Task Handle(UserDeactivatedEvent notification, CancellationToken ct)
    {
        _permissions.InvalidateCacheForUser(notification.UserId);
        return Task.CompletedTask;
    }
}
