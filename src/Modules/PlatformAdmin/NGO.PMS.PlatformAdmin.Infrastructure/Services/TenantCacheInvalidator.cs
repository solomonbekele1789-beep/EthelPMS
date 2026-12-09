using Microsoft.Extensions.Caching.Memory;
using NGO.PMS.PlatformAdmin.Application.Abstractions;

namespace NGO.PMS.PlatformAdmin.Infrastructure.Services;

public sealed class TenantCacheInvalidator : ITenantCacheInvalidator
{
    private readonly IMemoryCache _cache;

    public TenantCacheInvalidator(IMemoryCache cache) => _cache = cache;

    public void Invalidate(Guid tenantId) => _cache.Remove($"tenant:info:{tenantId}");
}
