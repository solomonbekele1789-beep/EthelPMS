using Microsoft.EntityFrameworkCore;
using NGO.PMS.Monitoring.Application.Services;
using NGO.PMS.Monitoring.Infrastructure.Persistence;

namespace NGO.PMS.Monitoring.Infrastructure.Services;

public sealed class SuperAdminRecipientProvider : ISuperAdminRecipientProvider
{
    private readonly MonitoringDbContext _db;

    public SuperAdminRecipientProvider(MonitoringDbContext db) => _db = db;

    public async Task<IReadOnlyList<Guid>> GetSuperAdminUserIdsAsync(CancellationToken ct)
    {
        try
        {
            var ids = await _db.Database
                .SqlQuery<Guid>(
                    $"""
                    SELECT DISTINCT ur.user_id AS "Value"
                    FROM identity.user_roles ur
                    INNER JOIN identity.roles r ON r.id = ur.role_id
                    WHERE LOWER(r.name) IN ('superadmin', 'platformadmin', 'super_admin')
                    """)
                .ToListAsync(ct);

            return ids;
        }
        catch
        {
            return [];
        }
    }
}
