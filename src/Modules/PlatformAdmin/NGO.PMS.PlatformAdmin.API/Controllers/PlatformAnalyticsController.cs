using System.Text;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace NGO.PMS.PlatformAdmin.API.Controllers;

[ApiController]
[Route("api/v1/platform/analytics")]
[Authorize(Policy = "SuperAdmin")]
public class PlatformAnalyticsController(IConfiguration configuration) : ControllerBase
{
    [HttpGet("overview")]
    public async Task<IActionResult> GetOverview(CancellationToken ct)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var statusCounts = (await conn.QueryAsync<StatusCountRow>(
            "SELECT status AS Status, COUNT(1)::int AS Count FROM platform.tenants WHERE is_deleted = false GROUP BY status"))
            .ToDictionary(x => x.Status, x => x.Count, StringComparer.OrdinalIgnoreCase);

        var totalTenants = statusCounts.Values.Sum();
        var activeTenants = statusCounts.GetValueOrDefault("Active");
        var trialTenants = statusCounts.GetValueOrDefault("Trial");
        var trialExpiredTenants = statusCounts.GetValueOrDefault("TrialExpired");
        var suspendedTenants = statusCounts.GetValueOrDefault("Suspended");
        var pausedTenants = statusCounts.GetValueOrDefault("Paused");
        var pendingTenants = statusCounts.GetValueOrDefault("Pending")
            + statusCounts.GetValueOrDefault("PendingActivation")
            + statusCounts.GetValueOrDefault("PendingApproval");

        var mrr = await conn.QueryFirstOrDefaultAsync<MrrRow>(
            """
            SELECT COALESCE(SUM(sp.price_monthly_usd), 0) AS MrrUsd,
                   COALESCE(SUM(sp.price_monthly_etb), 0) AS MrrEtb
            FROM platform.tenants t
            JOIN platform.subscription_packages sp ON sp.id = t.subscription_package_id
            WHERE t.is_deleted = false AND t.status = 'Active'
            """) ?? new MrrRow(0, 0);

        var totalUsers = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM identity.users WHERE is_deleted = false");
        var activeUsers = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM identity.users WHERE is_deleted = false AND is_active = true");
        var totalProjects = await conn.ExecuteScalarAsync<int>(
            "SELECT COUNT(1) FROM projects.projects WHERE is_deleted = false");

        long totalStorageBytes = 0;
        try
        {
            totalStorageBytes = await conn.ExecuteScalarAsync<long>(
                "SELECT COALESCE(SUM(file_size_bytes), 0) FROM content.documents WHERE is_deleted = false");
        }
        catch { /* Optional schema */ }

        var expiringTrials = (await conn.QueryAsync<ExpiringTrialItem>(
            """
            SELECT id AS Id, name AS Name, slug AS Slug, admin_email AS AdminEmail,
                   trial_ends_at AS TrialEndsAt, trial_extended_count AS TrialExtendedCount
            FROM platform.tenants
            WHERE is_deleted = false
              AND status = 'Trial'
              AND trial_ends_at IS NOT NULL
              AND trial_ends_at <= NOW() + INTERVAL '7 days'
            ORDER BY trial_ends_at ASC
            LIMIT 10
            """)).ToList();

        var planDistribution = (await conn.QueryAsync<PlanDistributionItem>(
            """
            SELECT sp.name AS PackageName,
                   COUNT(t.id)::int AS TenantCount,
                   COALESCE(SUM(CASE WHEN t.status = 'Active' THEN sp.price_monthly_usd ELSE 0 END), 0) AS MrrUsd
            FROM platform.subscription_packages sp
            LEFT JOIN platform.tenants t ON t.subscription_package_id = sp.id AND t.is_deleted = false
            GROUP BY sp.id, sp.name
            ORDER BY TenantCount DESC
            """)).ToList();

        // Integrate real monitoring.incidents & health_check_results (no duplication)
        int openIncidents = 0;
        int criticalIncidents = 0;
        var healthChecks = new List<HealthSnapshotItem>();
        try
        {
            var inc = await conn.QueryFirstOrDefaultAsync<IncidentCountRow>(
                """
                SELECT COUNT(1)::int AS OpenCount,
                       COUNT(1) FILTER (WHERE severity = 'Critical')::int AS CriticalCount
                FROM monitoring.incidents
                WHERE status NOT IN ('Resolved', 'Closed')
                """) ?? new IncidentCountRow(0, 0);
            openIncidents = inc.OpenCount;
            criticalIncidents = inc.CriticalCount;

            healthChecks = (await conn.QueryAsync<HealthSnapshotItem>(
                """
                SELECT DISTINCT ON (check_name)
                       check_name AS CheckName,
                       status AS Status,
                       duration_ms AS DurationMs,
                       checked_at AS CheckedAt
                FROM monitoring.health_check_results
                ORDER BY check_name, checked_at DESC
                """)).ToList();
        }
        catch { /* Monitoring tables may not be populated yet */ }

        var trend = (await conn.QueryAsync<DailyTrendPoint>(
            """
            SELECT snapshot_date AS Date,
                   COALESCE(SUM(total_users_count), 0)::int AS TotalUsers,
                   COALESCE(SUM(active_users_count), 0)::int AS ActiveUsers,
                   COALESCE(SUM(projects_count), 0)::int AS TotalProjects,
                   COALESCE(SUM(storage_bytes), 0)::bigint AS StorageBytes
            FROM platform.tenant_daily_usage
            WHERE snapshot_date >= CURRENT_DATE - INTERVAL '30 days'
            GROUP BY snapshot_date
            ORDER BY snapshot_date ASC
            """)).ToList();

        var trialPool = activeTenants + trialTenants + trialExpiredTenants;
        var conversionRate = trialPool > 0 ? Math.Round((decimal)activeTenants / trialPool * 100m, 1) : 0m;

        return Ok(new
        {
            totalTenants,
            activeTenants,
            trialTenants,
            trialExpiredTenants,
            suspendedTenants,
            pausedTenants,
            pendingTenants,
            mrrUsd = mrr.MrrUsd,
            mrrEtb = mrr.MrrEtb,
            totalUsers,
            activeUsers,
            totalProjects,
            totalStorageMb = Math.Round(totalStorageBytes / (1024d * 1024d), 2),
            trialConversionRate = conversionRate,
            openIncidents,
            criticalIncidents,
            statusBreakdown = statusCounts,
            planDistribution,
            expiringTrials,
            healthChecks,
            dailyTrend = trend
        });
    }

    [HttpGet("tenants/{tenantId:guid}")]
    public async Task<IActionResult> GetTenantAnalytics(Guid tenantId, CancellationToken ct)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var history = (await conn.QueryAsync<DailyTrendPoint>(
            """
            SELECT snapshot_date AS Date,
                   total_users_count AS TotalUsers,
                   active_users_count AS ActiveUsers,
                   projects_count AS TotalProjects,
                   storage_bytes AS StorageBytes
            FROM platform.tenant_daily_usage
            WHERE tenant_id = @TenantId
              AND snapshot_date >= CURRENT_DATE - INTERVAL '30 days'
            ORDER BY snapshot_date ASC
            """,
            new { TenantId = tenantId })).ToList();

        int openIncidents = 0;
        try
        {
            openIncidents = await conn.ExecuteScalarAsync<int>(
                "SELECT COUNT(1) FROM monitoring.incidents WHERE organization_id = @TenantId AND status NOT IN ('Resolved', 'Closed')",
                new { TenantId = tenantId });
        }
        catch { }

        var billing = await conn.QueryFirstOrDefaultAsync<TenantBillingRow>(
            """
            SELECT COALESCE(SUM(amount), 0) AS TotalBilled,
                   COALESCE(SUM(CASE WHEN status = 'Paid' THEN amount ELSE 0 END), 0) AS TotalPaid,
                   COUNT(1) FILTER (WHERE status IN ('Issued', 'Overdue'))::int AS UnpaidCount
            FROM platform.invoices
            WHERE tenant_id = @TenantId AND is_deleted = false
            """,
            new { TenantId = tenantId }) ?? new TenantBillingRow(0, 0, 0);

        return Ok(new
        {
            tenantId,
            openIncidents,
            totalBilled = billing.TotalBilled,
            totalPaid = billing.TotalPaid,
            unpaidInvoices = billing.UnpaidCount,
            dailyHistory = history
        });
    }

    [HttpGet("export.csv")]
    public async Task<IActionResult> ExportCsv(CancellationToken ct)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var rows = await conn.QueryAsync<TenantExportRow>(
            """
            SELECT t.slug AS Slug,
                   t.name AS Name,
                   t.status AS Status,
                   t.admin_email AS AdminEmail,
                   sp.name AS PackageName,
                   sp.price_monthly_usd AS MonthlyUsd,
                   t.max_users AS MaxUsers,
                   t.max_projects AS MaxProjects,
                   t.created_at AS CreatedAt,
                   (SELECT COUNT(1) FROM identity.users u WHERE u.organization_id = t.id AND u.is_deleted = false)::int AS CurrentUsers,
                   (SELECT COUNT(1) FROM projects.projects p WHERE p.organization_id = t.id AND p.is_deleted = false)::int AS CurrentProjects
            FROM platform.tenants t
            JOIN platform.subscription_packages sp ON sp.id = t.subscription_package_id
            WHERE t.is_deleted = false
            ORDER BY t.created_at DESC
            """);

        var sb = new StringBuilder();
        sb.AppendLine("Slug,Name,Status,AdminEmail,Package,MonthlyUSD,Users,MaxUsers,Projects,MaxProjects,CreatedAtUtc");
        foreach (var r in rows)
        {
            sb.AppendLine(string.Join(",",
                Csv(r.Slug), Csv(r.Name), Csv(r.Status), Csv(r.AdminEmail), Csv(r.PackageName),
                r.MonthlyUsd.ToString("0.00"), r.CurrentUsers, r.MaxUsers, r.CurrentProjects, r.MaxProjects,
                r.CreatedAt.UtcDateTime.ToString("yyyy-MM-dd HH:mm:ss")));
        }

        return File(Encoding.UTF8.GetBytes(sb.ToString()), "text/csv", $"ethelpms-tenants-{DateTime.UtcNow:yyyyMMdd}.csv");
    }

    private static string Csv(string? val) =>
        $"\"{(val ?? string.Empty).Replace("\"", "\"\"")}\"";

    private sealed record StatusCountRow(string Status, int Count);
    private sealed record MrrRow(decimal MrrUsd, decimal MrrEtb);
    private sealed record IncidentCountRow(int OpenCount, int CriticalCount);
    private sealed record TenantBillingRow(decimal TotalBilled, decimal TotalPaid, int UnpaidCount);
    private sealed record ExpiringTrialItem(Guid Id, string Name, string Slug, string AdminEmail, DateTimeOffset? TrialEndsAt, int TrialExtendedCount);
    private sealed record PlanDistributionItem(string PackageName, int TenantCount, decimal MrrUsd);
    private sealed record HealthSnapshotItem(string CheckName, string Status, int? DurationMs, DateTimeOffset CheckedAt);
    private sealed record DailyTrendPoint(DateTime Date, int TotalUsers, int ActiveUsers, int TotalProjects, long StorageBytes);
    private sealed record TenantExportRow(string Slug, string Name, string Status, string AdminEmail, string PackageName, decimal MonthlyUsd, int MaxUsers, int MaxProjects, DateTimeOffset CreatedAt, int CurrentUsers, int CurrentProjects);
}
