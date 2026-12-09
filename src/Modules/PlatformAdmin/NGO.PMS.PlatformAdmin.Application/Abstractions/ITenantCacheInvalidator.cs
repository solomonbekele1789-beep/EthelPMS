namespace NGO.PMS.PlatformAdmin.Application.Abstractions;

public interface ITenantCacheInvalidator
{
    void Invalidate(Guid tenantId);
}
