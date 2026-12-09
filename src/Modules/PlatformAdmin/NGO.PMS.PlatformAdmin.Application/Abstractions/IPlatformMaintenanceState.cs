namespace NGO.PMS.PlatformAdmin.Application.Abstractions;

/// <summary>
/// Cached platform-wide operational guardrails (maintenance mode and global module kill-switch).
/// </summary>
public interface IPlatformMaintenanceState
{
    Task<bool> IsMaintenanceModeEnabledAsync(CancellationToken ct = default);
    Task<bool> IsModuleGloballyDisabledAsync(string moduleName, CancellationToken ct = default);
    Task<string?> GetModuleMaintenanceMessageAsync(string moduleName, CancellationToken ct = default);
    void Invalidate();
}
