using Dapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace NGO.PMS.PlatformAdmin.Infrastructure.Jobs;

/// <summary>
/// Nightly Hangfire job that captures per-tenant usage metrics (users, projects, storage,
/// open monitoring incidents) into platform.tenant_daily_usage for trend analytics.
/// </summary>
public sealed class TenantDailyUsageSnapshotJob(
    IConfiguration configuration,
    ILogger<TenantDailyUsageSnapshotJob> logger)
{
    public async Task ExecuteAsync(CancellationToken ct = default)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connStr)) return;

        try
        {
            await using var conn = new NpgsqlConnection(connStr);
            var tenantIds = (await conn.QueryAsync<Guid>(
                "SELECT id FROM platform.tenants WHERE is_deleted = false AND status <> 'Decommissioned'")).ToList();

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            var captured = 0;

            foreach (var tenantId in tenantIds)
            {
                var totalUsers = await conn.ExecuteScalarAsync<int>(
                    "SELECT COUNT(1) FROM identity.users WHERE organization_id = @TenantId AND is_deleted = false",
                    new { TenantId = tenantId });

                var activeUsers = await conn.ExecuteScalarAsync<int>(
                    "SELECT COUNT(1) FROM identity.users WHERE organization_id = @TenantId AND is_deleted = false AND is_active = true",
                    new { TenantId = tenantId });

                var projects = await conn.ExecuteScalarAsync<int>(
                    "SELECT COUNT(1) FROM projects.projects WHERE organization_id = @TenantId AND is_deleted = false",
                    new { TenantId = tenantId });

                long storageBytes = 0;
                try
                {
                    storageBytes = await conn.ExecuteScalarAsync<long>(
                        "SELECT COALESCE(SUM(file_size_bytes), 0) FROM content.documents WHERE organization_id = @TenantId AND is_deleted = false",
                        new { TenantId = tenantId });
                }
                catch
                {
                    // Optional schema
                }

                int openIncidents = 0;
                try
                {
                    openIncidents = await conn.ExecuteScalarAsync<int>(
                        "SELECT COUNT(1) FROM monitoring.incidents WHERE organization_id = @TenantId AND status NOT IN ('Resolved', 'Closed')",
                        new { TenantId = tenantId });
                }
                catch
                {
                    // Optional schema
                }

                await conn.ExecuteAsync(
                    """
                    INSERT INTO platform.tenant_daily_usage
                        (tenant_id, snapshot_date, total_users_count, active_users_count, projects_count, storage_bytes, open_incidents_count)
                    VALUES
                        (@TenantId, @SnapshotDate, @TotalUsers, @ActiveUsers, @Projects, @StorageBytes, @OpenIncidents)
                    ON CONFLICT (tenant_id, snapshot_date)
                    DO UPDATE SET
                        total_users_count = EXCLUDED.total_users_count,
                        active_users_count = EXCLUDED.active_users_count,
                        projects_count = EXCLUDED.projects_count,
                        storage_bytes = EXCLUDED.storage_bytes,
                        open_incidents_count = EXCLUDED.open_incidents_count
                    """,
                    new
                    {
                        TenantId = tenantId,
                        SnapshotDate = today.ToDateTime(TimeOnly.MinValue),
                        TotalUsers = totalUsers,
                        ActiveUsers = activeUsers,
                        Projects = projects,
                        StorageBytes = storageBytes,
                        OpenIncidents = openIncidents
                    });
                captured++;
            }

            logger.LogInformation("TenantDailyUsageSnapshotJob captured daily metrics for {Count} tenants.", captured);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "TenantDailyUsageSnapshotJob failed.");
        }
    }
}
