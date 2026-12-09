using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.PlatformAdmin.Application;
using NGO.PMS.PlatformAdmin.Application.Abstractions;
using NGO.PMS.PlatformAdmin.Application.Subscriptions.Commands.CreateSubscriptionPackage;
using NGO.PMS.PlatformAdmin.Application.Subscriptions.Commands.UpdateSubscriptionPackage;
using NGO.PMS.PlatformAdmin.Application.Subscriptions.Queries.ListSubscriptionPackages;
using NGO.PMS.PlatformAdmin.Domain.Entities;

namespace NGO.PMS.PlatformAdmin.API.Controllers;

[ApiController]
[Route("api/v1/platform/subscriptions")]
[Route("api/v1/platform/packages")]
[Authorize(Policy = "SuperAdmin")]
public class SubscriptionsController : ControllerBase
{
    private readonly ISender _mediator;
    private readonly IPlatformDbContext _db;
    private readonly ITenantCacheInvalidator _cacheInvalidator;

    public SubscriptionsController(
        ISender mediator,
        IPlatformDbContext db,
        ITenantCacheInvalidator cacheInvalidator)
    {
        _mediator = mediator;
        _db = db;
        _cacheInvalidator = cacheInvalidator;
    }

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] bool includeArchived = false, CancellationToken ct = default)
    {
        var result = await _mediator.Send(new ListSubscriptionPackagesQuery(includeArchived), ct);
        return Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSubscriptionPackageCommand command, CancellationToken ct)
    {
        var id = await _mediator.Send(command, ct);
        return CreatedAtAction(nameof(List), new { }, new { id });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateSubscriptionPackageRequest request, CancellationToken ct)
    {
        var command = new UpdateSubscriptionPackageCommand(
            id,
            request.Name,
            request.MaxUsers,
            request.MaxProjects,
            request.IncludedModules,
            request.PriceMonthlyUsd,
            request.Code,
            request.Description,
            request.BadgeText,
            request.SortOrder,
            request.PriceAnnualUsd,
            request.PriceMonthlyEtb,
            request.PriceAnnualEtb,
            request.MaxStorageMb,
            request.ApiRequestsPerMinute,
            request.IsPublic);

        await _mediator.Send(command, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/archive")]
    public async Task<IActionResult> Archive(Guid id, CancellationToken ct)
    {
        var pkg = await _db.SubscriptionPackages.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (pkg is null) return NotFound(new { message = "Package not found." });

        pkg.Archive();
        await _db.SaveChangesAsync(ct);
        return Ok(new { success = true, isArchived = true });
    }

    [HttpPost("{id:guid}/unarchive")]
    public async Task<IActionResult> Unarchive(Guid id, CancellationToken ct)
    {
        var pkg = await _db.SubscriptionPackages.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (pkg is null) return NotFound(new { message = "Package not found." });

        pkg.Unarchive();
        await _db.SaveChangesAsync(ct);
        return Ok(new { success = true, isArchived = false });
    }

    [HttpPost("{id:guid}/clone")]
    public async Task<IActionResult> Clone(Guid id, [FromBody] ClonePackageRequest? request, CancellationToken ct)
    {
        var source = await _db.SubscriptionPackages.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (source is null) return NotFound(new { message = "Package not found." });

        var newName = string.IsNullOrWhiteSpace(request?.Name)
            ? $"{source.Name} (Copy)"
            : request.Name.Trim();

        if (await _db.SubscriptionPackages.AnyAsync(p => p.Name == newName, ct))
            newName = $"{newName} {DateTime.UtcNow:HHmmss}";

        var cloned = SubscriptionPackage.Create(
            newName,
            source.MaxUsers,
            source.MaxProjects,
            [.. source.IncludedModules],
            source.PriceMonthlyUsd,
            code: $"{source.Code ?? "plan"}-copy-{DateTime.UtcNow:HHmmss}",
            description: source.Description,
            badgeText: source.BadgeText,
            sortOrder: source.SortOrder + 1,
            priceAnnualUsd: source.PriceAnnualUsd,
            priceMonthlyEtb: source.PriceMonthlyEtb,
            priceAnnualEtb: source.PriceAnnualEtb,
            maxStorageMb: source.MaxStorageMb,
            apiRequestsPerMinute: source.ApiRequestsPerMinute,
            isPublic: false);

        _db.SubscriptionPackages.Add(cloned);
        await _db.SaveChangesAsync(ct);
        return CreatedAtAction(nameof(List), new { }, new { id = cloned.Id, name = cloned.Name });
    }

    [HttpPost("{id:guid}/sync-tenants")]
    public async Task<IActionResult> SyncTenants(Guid id, [FromQuery] bool forceOverrides = false, CancellationToken ct = default)
    {
        var pkg = await _db.SubscriptionPackages.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (pkg is null) return NotFound(new { message = "Package not found." });

        var tenants = await _db.Tenants
            .Include(t => t.TenantModules)
            .Where(t => t.SubscriptionPackageId == id && t.Status != "Decommissioned")
            .ToListAsync(ct);

        var includedSet = new HashSet<string>(pkg.IncludedModules, StringComparer.OrdinalIgnoreCase);

        foreach (var tenant in tenants)
        {
            tenant.UpdateQuotas(pkg.MaxUsers, pkg.MaxProjects, pkg.MaxStorageMb, pkg.ApiRequestsPerMinute);

            foreach (var mod in tenant.TenantModules)
            {
                if (mod.IsOverride && !forceOverrides) continue;
                var shouldEnable = includedSet.Contains(mod.ModuleName);
                mod.IsEnabled = shouldEnable;
                if (forceOverrides) mod.IsOverride = false;
            }

            foreach (var modName in includedSet)
            {
                if (!tenant.TenantModules.Any(m => m.ModuleName.Equals(modName, StringComparison.OrdinalIgnoreCase)))
                {
                    _db.TenantModules.Add(new TenantModule
                    {
                        TenantId = tenant.Id,
                        ModuleName = modName,
                        IsEnabled = true,
                        IsOverride = false,
                        EnabledAt = DateTimeOffset.UtcNow
                    });
                }
            }
        }

        await _db.SaveChangesAsync(ct);
        foreach (var tenant in tenants)
            _cacheInvalidator.Invalidate(tenant.Id);

        return Ok(new { success = true, syncedTenants = tenants.Count });
    }
}

public record UpdateSubscriptionPackageRequest(
    string Name,
    int MaxUsers,
    int MaxProjects,
    string[] IncludedModules,
    decimal PriceMonthlyUsd,
    string? Code = null,
    string? Description = null,
    string? BadgeText = null,
    int? SortOrder = null,
    decimal? PriceAnnualUsd = null,
    decimal? PriceMonthlyEtb = null,
    decimal? PriceAnnualEtb = null,
    int? MaxStorageMb = null,
    int? ApiRequestsPerMinute = null,
    bool? IsPublic = null);

public record ClonePackageRequest(string? Name);
