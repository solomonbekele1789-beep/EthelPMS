using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using NGO.PMS.PlatformAdmin.Application.Abstractions;
using Npgsql;

namespace NGO.PMS.PlatformAdmin.API.Controllers;

[ApiController]
[Route("api/v1/platform/operations")]
[Authorize(Policy = "SuperAdmin")]
public class OperationsController(
    IConfiguration configuration,
    IPlatformMaintenanceState maintenanceState) : ControllerBase
{
    // ── Maintenance Mode ────────────────────────────────────────
    [HttpGet("maintenance")]
    public async Task<IActionResult> GetMaintenance(CancellationToken ct)
    {
        var enabled = await maintenanceState.IsMaintenanceModeEnabledAsync(ct);
        return Ok(new { enabled });
    }

    [HttpPut("maintenance")]
    public async Task<IActionResult> SetMaintenance([FromBody] SetMaintenanceRequest request, CancellationToken ct)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        await conn.ExecuteAsync(
            """
            INSERT INTO platform.feature_flags (key, name, description, is_enabled, rollout_percentage)
            VALUES ('platform.maintenance_mode', 'Global Maintenance Mode', 'Platform-wide maintenance gate.', @Enabled, 100)
            ON CONFLICT (key) DO UPDATE SET is_enabled = @Enabled, updated_at = NOW()
            """,
            new { request.Enabled });

        maintenanceState.Invalidate();
        return Ok(new { success = true, enabled = request.Enabled });
    }

    // ── Feature Flags ───────────────────────────────────────────
    [HttpGet("feature-flags")]
    public async Task<IActionResult> ListFeatureFlags(CancellationToken ct)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var flags = await conn.QueryAsync<FeatureFlagRow>(
            """
            SELECT id AS Id, key AS Key, name AS Name, description AS Description,
                   is_enabled AS IsEnabled, rollout_percentage AS RolloutPercentage,
                   updated_at AS UpdatedAt
            FROM platform.feature_flags
            WHERE is_deleted = false
            ORDER BY key ASC
            """);

        return Ok(flags);
    }

    [HttpPost("feature-flags")]
    public async Task<IActionResult> CreateFeatureFlag([FromBody] CreateFeatureFlagRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Key) || string.IsNullOrWhiteSpace(request.Name))
            return BadRequest(new { message = "Flag key and name are required." });

        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var id = Guid.NewGuid();
        await conn.ExecuteAsync(
            """
            INSERT INTO platform.feature_flags (id, key, name, description, is_enabled, rollout_percentage)
            VALUES (@Id, @Key, @Name, @Description, @IsEnabled, @RolloutPercentage)
            """,
            new
            {
                Id = id,
                Key = request.Key.Trim().ToLowerInvariant(),
                Name = request.Name.Trim(),
                request.Description,
                request.IsEnabled,
                RolloutPercentage = Math.Clamp(request.RolloutPercentage, 0, 100)
            });

        maintenanceState.Invalidate();
        return Created(string.Empty, new { id, key = request.Key.Trim().ToLowerInvariant() });
    }

    [HttpPut("feature-flags/{key}")]
    public async Task<IActionResult> UpdateFeatureFlag(string key, [FromBody] UpdateFeatureFlagRequest request, CancellationToken ct)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var rows = await conn.ExecuteAsync(
            """
            UPDATE platform.feature_flags
            SET is_enabled = @IsEnabled,
                rollout_percentage = COALESCE(@RolloutPercentage, rollout_percentage),
                description = COALESCE(@Description, description),
                updated_at = NOW()
            WHERE key = @Key AND is_deleted = false
            """,
            new
            {
                Key = key,
                request.IsEnabled,
                request.RolloutPercentage,
                request.Description
            });

        if (rows == 0) return NotFound(new { message = $"Feature flag '{key}' not found." });
        maintenanceState.Invalidate();
        return Ok(new { success = true, key, isEnabled = request.IsEnabled });
    }

    // ── Global Module Catalog / Kill-Switch ─────────────────────
    [HttpGet("module-catalog")]
    public async Task<IActionResult> ListModuleCatalog(CancellationToken ct)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var modules = await conn.QueryAsync<ModuleCatalogRow>(
            """
            SELECT module_name AS ModuleName, display_name AS DisplayName, category AS Category,
                   is_core AS IsCore, globally_enabled AS GloballyEnabled,
                   maintenance_message AS MaintenanceMessage, sort_order AS SortOrder, updated_at AS UpdatedAt
            FROM platform.module_catalog
            ORDER BY sort_order ASC, display_name ASC
            """);

        return Ok(modules);
    }

    [HttpPut("module-catalog/{moduleName}")]
    public async Task<IActionResult> UpdateModuleCatalog(
        string moduleName, [FromBody] UpdateModuleCatalogRequest request, CancellationToken ct)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var isCore = await conn.ExecuteScalarAsync<bool?>(
            "SELECT is_core FROM platform.module_catalog WHERE module_name = @ModuleName",
            new { ModuleName = moduleName });

        if (!isCore.HasValue) return NotFound(new { message = $"Module '{moduleName}' not found." });
        if (isCore.Value && !request.GloballyEnabled)
            return BadRequest(new { message = $"Core module '{moduleName}' cannot be globally disabled." });

        await conn.ExecuteAsync(
            """
            UPDATE platform.module_catalog
            SET globally_enabled = @GloballyEnabled,
                maintenance_message = @MaintenanceMessage,
                updated_at = NOW()
            WHERE module_name = @ModuleName
            """,
            new { ModuleName = moduleName, request.GloballyEnabled, request.MaintenanceMessage });

        maintenanceState.Invalidate();
        return Ok(new { success = true, moduleName, globallyEnabled = request.GloballyEnabled });
    }

    // ── Platform Announcements ──────────────────────────────────
    [HttpGet("announcements")]
    public async Task<IActionResult> ListAnnouncements(CancellationToken ct)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var items = await conn.QueryAsync<AnnouncementRow>(
            """
            SELECT id AS Id, title AS Title, body AS Body, severity AS Severity,
                   target_scope AS TargetScope, target_tenant_id AS TargetTenantId,
                   is_active AS IsActive, starts_at AS StartsAt, ends_at AS EndsAt,
                   created_at AS CreatedAt
            FROM platform.announcements
            WHERE is_deleted = false
            ORDER BY created_at DESC
            """);

        return Ok(items);
    }

    [HttpPost("announcements")]
    public async Task<IActionResult> CreateAnnouncement([FromBody] CreateAnnouncementRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Body))
            return BadRequest(new { message = "Title and body are required." });

        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var id = Guid.NewGuid();
        await conn.ExecuteAsync(
            """
            INSERT INTO platform.announcements
                (id, title, body, severity, target_scope, target_tenant_id, is_active, starts_at, ends_at)
            VALUES
                (@Id, @Title, @Body, @Severity, @TargetScope, @TargetTenantId, @IsActive, @StartsAt, @EndsAt)
            """,
            new
            {
                Id = id,
                Title = request.Title.Trim(),
                Body = request.Body.Trim(),
                Severity = string.IsNullOrWhiteSpace(request.Severity) ? "Info" : request.Severity.Trim(),
                TargetScope = string.IsNullOrWhiteSpace(request.TargetScope) ? "AllTenants" : request.TargetScope.Trim(),
                request.TargetTenantId,
                request.IsActive,
                StartsAt = request.StartsAt ?? DateTimeOffset.UtcNow,
                request.EndsAt
            });

        return Created(string.Empty, new { id });
    }

    [HttpPut("announcements/{id:guid}")]
    public async Task<IActionResult> UpdateAnnouncement(Guid id, [FromBody] UpdateAnnouncementRequest request, CancellationToken ct)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var rows = await conn.ExecuteAsync(
            """
            UPDATE platform.announcements
            SET title = COALESCE(@Title, title),
                body = COALESCE(@Body, body),
                severity = COALESCE(@Severity, severity),
                is_active = COALESCE(@IsActive, is_active),
                ends_at = @EndsAt,
                updated_at = NOW()
            WHERE id = @Id AND is_deleted = false
            """,
            new { Id = id, request.Title, request.Body, request.Severity, request.IsActive, request.EndsAt });

        if (rows == 0) return NotFound(new { message = "Announcement not found." });
        return Ok(new { success = true });
    }

    [HttpDelete("announcements/{id:guid}")]
    public async Task<IActionResult> DeleteAnnouncement(Guid id, CancellationToken ct)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var rows = await conn.ExecuteAsync(
            "UPDATE platform.announcements SET is_deleted = true, deleted_at = NOW(), is_active = false WHERE id = @Id AND is_deleted = false",
            new { Id = id });

        if (rows == 0) return NotFound(new { message = "Announcement not found." });
        return NoContent();
    }

    private sealed record FeatureFlagRow(Guid Id, string Key, string Name, string? Description, bool IsEnabled, int RolloutPercentage, DateTimeOffset UpdatedAt);
    private sealed record ModuleCatalogRow(string ModuleName, string DisplayName, string Category, bool IsCore, bool GloballyEnabled, string? MaintenanceMessage, int SortOrder, DateTimeOffset UpdatedAt);
    private sealed record AnnouncementRow(Guid Id, string Title, string Body, string Severity, string TargetScope, Guid? TargetTenantId, bool IsActive, DateTimeOffset StartsAt, DateTimeOffset? EndsAt, DateTimeOffset CreatedAt);
}

public record SetMaintenanceRequest(bool Enabled);
public record CreateFeatureFlagRequest(string Key, string Name, string? Description, bool IsEnabled, int RolloutPercentage = 100);
public record UpdateFeatureFlagRequest(bool IsEnabled, int? RolloutPercentage = null, string? Description = null);
public record UpdateModuleCatalogRequest(bool GloballyEnabled, string? MaintenanceMessage = null);
public record CreateAnnouncementRequest(string Title, string Body, string Severity = "Info", string TargetScope = "AllTenants", Guid? TargetTenantId = null, bool IsActive = true, DateTimeOffset? StartsAt = null, DateTimeOffset? EndsAt = null);
public record UpdateAnnouncementRequest(string? Title, string? Body, string? Severity, bool? IsActive, DateTimeOffset? EndsAt);
