using MediatR;
using Microsoft.Extensions.Caching.Memory;
using NGO.PMS.PlatformAdmin.Domain.Events;

namespace NGO.PMS.API.EventHandlers;

/// <summary>
/// Clears per-tenant info cache when a module is toggled or tenant is suspended,
/// so the next request re-reads the updated state from the database.
/// Cache key matches TenantResolutionMiddleware's "tenant:info:{tenantId}".
/// </summary>
public sealed class TenantModuleToggledCacheHandler
    : INotificationHandler<TenantModuleToggledEvent>,
      INotificationHandler<TenantSuspendedEvent>,
      INotificationHandler<TenantActivatedEvent>
{
    private readonly IMemoryCache _cache;

    public TenantModuleToggledCacheHandler(IMemoryCache cache)
        => _cache = cache;

    public Task Handle(TenantModuleToggledEvent notification, CancellationToken ct)
    {
        _cache.Remove($"tenant:info:{notification.TenantId}");
        return Task.CompletedTask;
    }

    public Task Handle(TenantSuspendedEvent notification, CancellationToken ct)
    {
        _cache.Remove($"tenant:info:{notification.TenantId}");
        return Task.CompletedTask;
    }

    public Task Handle(TenantActivatedEvent notification, CancellationToken ct)
    {
        _cache.Remove($"tenant:info:{notification.TenantId}");
        return Task.CompletedTask;
    }
}
