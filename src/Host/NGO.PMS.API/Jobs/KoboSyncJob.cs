using Hangfire;
using NGO.PMS.ImportExport.Application.Abstractions;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.API.Jobs;

/// <summary>
/// Hangfire recurring job that runs scheduled KoboToolbox data sync configurations
/// inside each tenant's BackgroundOrganizationContext.
/// </summary>
[DisableConcurrentExecution(timeoutInSeconds: 120)]
public sealed class KoboSyncJob(
    IServiceScopeFactory scopeFactory,
    ILogger<KoboSyncJob> logger)
{
    public async Task ExecuteAsync()
    {
        List<KoboScheduledSyncTarget> targets;
        await using (var discoveryScope = scopeFactory.CreateAsyncScope())
        {
            var executor = discoveryScope.ServiceProvider.GetRequiredService<IDataSyncExecutor>();
            targets = await executor.GetScheduledKoboTargetsAsync();
        }

        var nowUtc = DateTime.UtcNow;
        foreach (var target in targets)
        {
            if (!IsScheduleDue(target.SyncFrequency, target.LastSyncAt, nowUtc))
                continue;

            try
            {
                await using var tenantScope = scopeFactory.CreateAsyncScope();
                using var _ = BackgroundOrganizationContext.Use(target.OrganizationId);
                var executor = tenantScope.ServiceProvider.GetRequiredService<IDataSyncExecutor>();
                var result = await executor.ExecuteSyncAsync(target.ConfigId);
                logger.LogInformation(
                    "Scheduled Kobo sync {ConfigId} (Org {OrgId}) finished with status {Status}: {Summary}",
                    target.ConfigId, target.OrganizationId, result.Status, result.Summary);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex,
                    "Scheduled Kobo sync {ConfigId} (Org {OrgId}) failed",
                    target.ConfigId, target.OrganizationId);
            }
        }
    }

    internal static bool IsScheduleDue(string? cronExpression, DateTime? lastSyncUtc, DateTime nowUtc)
    {
        if (string.IsNullOrWhiteSpace(cronExpression))
            return false;

        var parts = cronExpression.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 5)
            return false;

        // Evaluate minute-by-minute back to lastSyncUtc (capped at 24h)
        var floorUtc = lastSyncUtc.HasValue
            ? new DateTime(lastSyncUtc.Value.Year, lastSyncUtc.Value.Month, lastSyncUtc.Value.Day, lastSyncUtc.Value.Hour, lastSyncUtc.Value.Minute, 0, DateTimeKind.Utc).AddMinutes(1)
            : new DateTime(nowUtc.Year, nowUtc.Month, nowUtc.Day, nowUtc.Hour, nowUtc.Minute, 0, DateTimeKind.Utc);

        var maxLookback = nowUtc.AddHours(-24);
        if (floorUtc < maxLookback)
            floorUtc = new DateTime(maxLookback.Year, maxLookback.Month, maxLookback.Day, maxLookback.Hour, maxLookback.Minute, 0, DateTimeKind.Utc);

        var current = new DateTime(nowUtc.Year, nowUtc.Month, nowUtc.Day, nowUtc.Hour, nowUtc.Minute, 0, DateTimeKind.Utc);
        for (var cursor = floorUtc; cursor <= current; cursor = cursor.AddMinutes(1))
        {
            if (MatchesCron(parts, cursor))
                return true;
        }

        return false;
    }

    private static bool MatchesCron(string[] parts, DateTime utc)
        => MatchesField(parts[0], utc.Minute, 0, 59)
        && MatchesField(parts[1], utc.Hour, 0, 23)
        && MatchesField(parts[2], utc.Day, 1, 31)
        && MatchesField(parts[3], utc.Month, 1, 12)
        && MatchesField(parts[4], (int)utc.DayOfWeek, 0, 6);

    private static bool MatchesField(string expr, int value, int min, int max)
    {
        foreach (var token in expr.Split(',', StringSplitOptions.RemoveEmptyEntries))
        {
            var stepSplit = token.Split('/');
            var step = 1;
            if (stepSplit.Length == 2 && (!int.TryParse(stepSplit[1], out step) || step <= 0))
                return false;

            var rangePart = stepSplit[0];
            int start, end;
            if (rangePart == "*")
            {
                start = min;
                end = max;
            }
            else if (rangePart.Contains('-'))
            {
                var bounds = rangePart.Split('-');
                if (bounds.Length != 2 || !int.TryParse(bounds[0], out start) || !int.TryParse(bounds[1], out end))
                    return false;
            }
            else
            {
                if (!int.TryParse(rangePart, out start))
                    return false;
                end = stepSplit.Length == 2 ? max : start;
            }

            if (value >= start && value <= end && (value - start) % step == 0)
                return true;
        }

        return false;
    }
}
