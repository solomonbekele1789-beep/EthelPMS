using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace NGO.PMS.Monitoring.Infrastructure.HealthChecks;

public sealed class MemoryHealthCheck : IHealthCheck
{
    private const double WarningThresholdPct = 75.0;
    private const double CriticalThresholdPct = 90.0;

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var info = GC.GetGCMemoryInfo();
            var totalBytes = info.TotalAvailableMemoryBytes;

            if (totalBytes == 0)
                return Task.FromResult(HealthCheckResult.Healthy("Memory size unknown."));

            var allocatedBytes = GC.GetTotalMemory(forceFullCollection: false);
            var usedPct = (double)allocatedBytes / totalBytes * 100.0;

            var data = new Dictionary<string, object>
            {
                ["used_pct"] = Math.Round(usedPct, 1),
                ["allocated_mb"] = Math.Round(allocatedBytes / 1_048_576.0, 1),
                ["available_mb"] = Math.Round(totalBytes / 1_048_576.0, 1)
            };

            if (usedPct >= CriticalThresholdPct)
                return Task.FromResult(HealthCheckResult.Unhealthy(
                    $"Memory {usedPct:F1}% used (critical threshold: {CriticalThresholdPct}%)", data: data));

            if (usedPct >= WarningThresholdPct)
                return Task.FromResult(HealthCheckResult.Degraded(
                    $"Memory {usedPct:F1}% used (warning threshold: {WarningThresholdPct}%)", data: data));

            return Task.FromResult(HealthCheckResult.Healthy(
                $"Memory {usedPct:F1}% used", data: data));
        }
        catch (Exception ex)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy("Memory check failed.", ex));
        }
    }
}
