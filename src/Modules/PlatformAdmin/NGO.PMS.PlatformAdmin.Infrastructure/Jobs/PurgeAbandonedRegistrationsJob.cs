using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NGO.PMS.PlatformAdmin.Application;
using NGO.PMS.PlatformAdmin.Domain.Constants;

namespace NGO.PMS.PlatformAdmin.Infrastructure.Jobs;

public sealed class PurgeAbandonedRegistrationsJob
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PurgeAbandonedRegistrationsJob> _logger;

    public PurgeAbandonedRegistrationsJob(
        IServiceScopeFactory scopeFactory,
        ILogger<PurgeAbandonedRegistrationsJob> logger)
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

            var cutoff = DateTimeOffset.UtcNow.AddHours(-48);
            var abandoned = await db.Tenants
                .Where(t => t.Status == TenantStatus.PendingActivation && t.CreatedAt < cutoff)
                .ToListAsync(ct);

            if (abandoned.Count == 0) return;

            db.Tenants.RemoveRange(abandoned);
            await db.SaveChangesAsync(ct);
            _logger.LogInformation("Purged {Count} abandoned PendingActivation tenant registrations", abandoned.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in PurgeAbandonedRegistrationsJob");
        }
    }
}
