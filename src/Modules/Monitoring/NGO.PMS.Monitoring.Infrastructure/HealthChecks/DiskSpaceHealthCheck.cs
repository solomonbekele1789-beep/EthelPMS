using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace NGO.PMS.Monitoring.Infrastructure.HealthChecks;

public sealed class DiskSpaceHealthCheck : IHealthCheck
{
    private const double WarningThresholdPct = 80.0;
    private const double CriticalThresholdPct = 95.0;

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var root = Path.GetPathRoot(AppContext.BaseDirectory) ?? "/";
            var drive = new DriveInfo(root);

            if (!drive.IsReady)
                return Task.FromResult(HealthCheckResult.Unhealthy("Drive not ready."));

            var totalBytes = drive.TotalSize;
            if (totalBytes == 0)
                return Task.FromResult(HealthCheckResult.Healthy("Drive size unknown."));

            var usedBytes = totalBytes - drive.AvailableFreeSpace;
            var usedPct = (double)usedBytes / totalBytes * 100.0;

            var data = new Dictionary<string, object>
            {
                ["used_pct"] = Math.Round(usedPct, 1),
                ["free_gb"] = Math.Round(drive.AvailableFreeSpace / 1_073_741_824.0, 2),
                ["total_gb"] = Math.Round(totalBytes / 1_073_741_824.0, 2)
            };

            if (usedPct >= CriticalThresholdPct)
                return Task.FromResult(HealthCheckResult.Unhealthy(
                    $"Disk {usedPct:F1}% used (critical threshold: {CriticalThresholdPct}%)", data: data));

            if (usedPct >= WarningThresholdPct)
                return Task.FromResult(HealthCheckResult.Degraded(
                    $"Disk {usedPct:F1}% used (warning threshold: {WarningThresholdPct}%)", data: data));

            return Task.FromResult(HealthCheckResult.Healthy(
                $"Disk {usedPct:F1}% used", data: data));
        }
        catch (Exception ex)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy("Disk check failed.", ex));
        }
    }
}
