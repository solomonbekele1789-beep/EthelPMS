using Microsoft.EntityFrameworkCore;
using NGO.PMS.Monitoring.Application.Services;
using NGO.PMS.Monitoring.Infrastructure.Persistence;

namespace NGO.PMS.Monitoring.Infrastructure.Services;

public sealed class ActiveTenantCounter : IActiveTenantCounter
{
    private readonly MonitoringDbContext _db;

    public ActiveTenantCounter(MonitoringDbContext db) => _db = db;

    public async Task<int> GetActiveCountAsync(CancellationToken ct)
    {
        try
        {
            var result = await _db.Database
                .SqlQuery<int>($"SELECT COUNT(*)::int FROM platform.tenants WHERE status = 'Active'")
                .FirstOrDefaultAsync(ct);
            return result;
        }
        catch
        {
            return 1;
        }
    }
}
