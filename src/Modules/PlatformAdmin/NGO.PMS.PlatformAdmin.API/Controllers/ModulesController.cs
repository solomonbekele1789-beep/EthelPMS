using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.PlatformAdmin.Application;
using NGO.PMS.PlatformAdmin.Application.Abstractions;
using NGO.PMS.PlatformAdmin.Application.Tenants.Commands.ToggleModule;
using NGO.PMS.PlatformAdmin.Application.Tenants.Queries.ListTenantModules;
using NGO.PMS.PlatformAdmin.Domain.Constants;
using NGO.PMS.PlatformAdmin.Domain.Entities;

namespace NGO.PMS.PlatformAdmin.API.Controllers;

[ApiController]
[Route("api/v1/platform/tenants/{tenantId:guid}/modules")]
[Authorize(Policy = "SuperAdmin")]
public class ModulesController : ControllerBase
{
    private readonly ISender _mediator;
    private readonly IPlatformDbContext _db;
    private readonly ITenantCacheInvalidator _cacheInvalidator;

    public ModulesController(
        ISender mediator,
        IPlatformDbContext db,
        ITenantCacheInvalidator cacheInvalidator)
    {
        _mediator = mediator;
        _db = db;
        _cacheInvalidator = cacheInvalidator;
    }

    [HttpGet]
    public async Task<IActionResult> List(Guid tenantId, CancellationToken ct)
    {
        var result = await _mediator.Send(new ListTenantModulesQuery(tenantId), ct);
        return Ok(result);
    }

    [HttpPut("{moduleName}")]
    public async Task<IActionResult> Toggle(
        Guid tenantId, string moduleName, [FromBody] ToggleModuleRequest request, CancellationToken ct)
    {
        await _mediator.Send(new ToggleModuleCommand(tenantId, moduleName, request.Enabled), ct);
        return Ok(new { success = true, message = $"Module '{moduleName}' {(request.Enabled ? "enabled" : "disabled")}." });
    }

    [HttpPut("bulk")]
    public async Task<IActionResult> BulkUpdate(
        Guid tenantId, [FromBody] BulkToggleModulesRequest request, CancellationToken ct)
    {
        var tenantExists = await _db.Tenants.AnyAsync(t => t.Id == tenantId, ct);
        if (!tenantExists) return NotFound(new { message = "Tenant not found." });

        var existing = await _db.TenantModules
            .Where(m => m.TenantId == tenantId)
            .ToListAsync(ct);

        var now = DateTimeOffset.UtcNow;
        var updated = 0;

        foreach (var item in request.Modules)
        {
            if (!PlatformModules.IsValid(item.ModuleName)) continue;
            if (!item.Enabled && PlatformModules.CoreLocked.Contains(item.ModuleName, StringComparer.OrdinalIgnoreCase)) continue;

            var mod = existing.FirstOrDefault(m => m.ModuleName.Equals(item.ModuleName, StringComparison.OrdinalIgnoreCase));
            if (mod is null)
            {
                _db.TenantModules.Add(new TenantModule
                {
                    TenantId = tenantId,
                    ModuleName = item.ModuleName,
                    IsEnabled = item.Enabled,
                    IsOverride = true,
                    OverrideReason = request.Reason,
                    EnabledAt = item.Enabled ? now : null,
                    DisabledAt = item.Enabled ? null : now
                });
            }
            else
            {
                mod.IsEnabled = item.Enabled;
                mod.IsOverride = true;
                mod.OverrideReason = request.Reason;
                if (item.Enabled) { mod.EnabledAt = now; mod.DisabledAt = null; }
                else { mod.DisabledAt = now; }
            }
            updated++;
        }

        await _db.SaveChangesAsync(ct);
        _cacheInvalidator.Invalidate(tenantId);
        return Ok(new { success = true, updatedCount = updated });
    }
}

public record ToggleModuleRequest(bool Enabled);
public record BulkModuleToggleItem(string ModuleName, bool Enabled);
public record BulkToggleModulesRequest(List<BulkModuleToggleItem> Modules, string? Reason = null);
