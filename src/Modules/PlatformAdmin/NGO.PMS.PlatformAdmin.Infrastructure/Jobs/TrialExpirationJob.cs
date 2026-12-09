using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NGO.PMS.PlatformAdmin.Application;
using NGO.PMS.PlatformAdmin.Application.Abstractions;
using NGO.PMS.PlatformAdmin.Domain.Constants;

namespace NGO.PMS.PlatformAdmin.Infrastructure.Jobs;

public sealed class TrialExpirationJob
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<TrialExpirationJob> _logger;

    public TrialExpirationJob(
        IServiceScopeFactory scopeFactory,
        ILogger<TrialExpirationJob> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    public async Task ExecuteAsync(CancellationToken ct = default)
    {
        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var db = scope.ServiceProvider.GetRequiredService<IPlatformDbContext>();
            var brevo = scope.ServiceProvider.GetRequiredService<IBrevoEmailClient>();
            var cacheInvalidator = scope.ServiceProvider.GetRequiredService<ITenantCacheInvalidator>();

            var now = DateTimeOffset.UtcNow;
            var trialTenants = await db.Tenants
                .Where(t => t.Status == TenantStatus.Trial && t.TrialEndsAt != null)
                .ToListAsync(ct);

            foreach (var tenant in trialTenants)
            {
                var remaining = tenant.TrialEndsAt!.Value - now;

                if (remaining <= TimeSpan.Zero)
                {
                    tenant.MarkTrialExpired();
                    if (!tenant.TrialExpiredEmailAt.HasValue)
                    {
                        await brevo.SendTrialLifecycleEmailAsync(tenant.AdminEmail, tenant.Name, 0, tenant.TrialLockMode, ct);
                        tenant.MarkTrialExpiredEmailSent();
                    }
                    cacheInvalidator.Invalidate(tenant.Id);
                    _logger.LogInformation("Tenant {TenantId} ({Slug}) trial expired; lock mode: {Mode}", tenant.Id, tenant.Slug, tenant.TrialLockMode);
                }
                else if (remaining.TotalDays <= 2 && !tenant.TrialWarned2dAt.HasValue)
                {
                    await brevo.SendTrialLifecycleEmailAsync(tenant.AdminEmail, tenant.Name, 2, tenant.TrialLockMode, ct);
                    tenant.MarkTrialWarned2d();
                }
                else if (remaining.TotalDays <= 7 && !tenant.TrialWarned7dAt.HasValue)
                {
                    await brevo.SendTrialLifecycleEmailAsync(tenant.AdminEmail, tenant.Name, 7, tenant.TrialLockMode, ct);
                    tenant.MarkTrialWarned7d();
                }
            }

            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in TrialExpirationJob");
        }
    }
}
