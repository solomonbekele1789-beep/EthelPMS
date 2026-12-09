using Dapper;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NGO.PMS.PlatformAdmin.Application.Abstractions;
using Npgsql;

namespace NGO.PMS.PlatformAdmin.Infrastructure.Services;

public sealed class PlatformMaintenanceState(
    IMemoryCache cache,
    IConfiguration configuration,
    ILogger<PlatformMaintenanceState> logger) : IPlatformMaintenanceState
{
    private const string MaintenanceCacheKey = "platform:state:maintenance_mode";
    private const string DisabledModulesCacheKey = "platform:state:disabled_modules";
    private static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(15);

    public async Task<bool> IsMaintenanceModeEnabledAsync(CancellationToken ct = default)
    {
        return await cache.GetOrCreateAsync(MaintenanceCacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheTtl;
            var connStr = configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connStr)) return false;
            try
            {
                await using var conn = new NpgsqlConnection(connStr);
                return await conn.ExecuteScalarAsync<bool>(
                    "SELECT COALESCE((SELECT is_enabled FROM platform.feature_flags WHERE key = 'platform.maintenance_mode' AND is_deleted = false LIMIT 1), false)");
            }
            catch (Exception ex)
            {
                logger.LogDebug(ex, "Maintenance mode check skipped.");
                return false;
            }
        });
    }

    public async Task<bool> IsModuleGloballyDisabledAsync(string moduleName, CancellationToken ct = default)
    {
        var map = await GetDisabledModulesAsync(ct);
        return map.ContainsKey(moduleName);
    }

    public async Task<string?> GetModuleMaintenanceMessageAsync(string moduleName, CancellationToken ct = default)
    {
        var map = await GetDisabledModulesAsync(ct);
        return map.TryGetValue(moduleName, out var msg) ? msg : null;
    }

    public void Invalidate()
    {
        cache.Remove(MaintenanceCacheKey);
        cache.Remove(DisabledModulesCacheKey);
    }

    private sealed record DisabledModuleRow(string ModuleName, string? MaintenanceMessage);

    private async Task<Dictionary<string, string?>> GetDisabledModulesAsync(CancellationToken ct)
    {
        return await cache.GetOrCreateAsync(DisabledModulesCacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheTtl;
            var result = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
            var connStr = configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connStr)) return result;
            try
            {
                await using var conn = new NpgsqlConnection(connStr);
                var rows = await conn.QueryAsync<DisabledModuleRow>(
                    "SELECT module_name AS ModuleName, maintenance_message AS MaintenanceMessage FROM platform.module_catalog WHERE globally_enabled = false");
                foreach (var row in rows)
                    result[row.ModuleName] = row.MaintenanceMessage;
            }
            catch (Exception ex)
            {
                logger.LogDebug(ex, "Module catalog kill-switch lookup skipped.");
            }
            return result;
        }) ?? new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
    }
}
