using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.PlatformAdmin.Application;
using NGO.PMS.PlatformAdmin.Application.Abstractions;
using NGO.PMS.PlatformAdmin.Application.Tenants.Commands.ActivateTenant;
using NGO.PMS.PlatformAdmin.Application.Tenants.Commands.CreateTenant;
using NGO.PMS.PlatformAdmin.Application.Tenants.Commands.ProvisionTenant;
using NGO.PMS.PlatformAdmin.Application.Tenants.Commands.ReactivateTenant;
using NGO.PMS.PlatformAdmin.Application.Tenants.Commands.SuspendTenant;
using NGO.PMS.PlatformAdmin.Application.Tenants.Commands.UpdateTenant;
using NGO.PMS.PlatformAdmin.Application.Tenants.Commands.UpdateTenantBranding;
using NGO.PMS.PlatformAdmin.Application.Tenants.Commands.UpdateSubscription;
using NGO.PMS.PlatformAdmin.Application.Tenants.Queries.GetProvisioningStatus;
using NGO.PMS.PlatformAdmin.Application.Tenants.Queries.GetTenant;
using NGO.PMS.PlatformAdmin.Application.Tenants.Queries.GetTenantUsage;
using NGO.PMS.PlatformAdmin.Application.Tenants.Queries.ListTenants;
using NGO.PMS.PlatformAdmin.Domain.Constants;

namespace NGO.PMS.PlatformAdmin.API.Controllers;

[ApiController]
[Route("api/v1/platform/tenants")]
[Authorize(Policy = "SuperAdmin")]
public class TenantsController : ControllerBase
{
    private readonly ISender _mediator;
    private readonly IPlatformDbContext _db;
    private readonly ITenantCacheInvalidator _cacheInvalidator;
    private readonly ITenantSessionRevoker _sessionRevoker;

    public TenantsController(
        ISender mediator,
        IPlatformDbContext db,
        ITenantCacheInvalidator cacheInvalidator,
        ITenantSessionRevoker sessionRevoker)
    {
        _mediator = mediator;
        _db = db;
        _cacheInvalidator = cacheInvalidator;
        _sessionRevoker = sessionRevoker;
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null, [FromQuery] string? status = null,
        CancellationToken ct = default)
    {
        var result = await _mediator.Send(new ListTenantsQuery(page, pageSize, search, status), ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        var result = await _mediator.Send(new GetTenantQuery(id), ct);
        return Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateTenantCommand command, CancellationToken ct)
    {
        var id = await _mediator.Send(command, ct);
        return CreatedAtAction(nameof(Get), new { id }, new { id });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateTenantCommand command, CancellationToken ct)
    {
        if (id != command.TenantId)
            return BadRequest(new { message = "Route ID does not match body TenantId." });
        await _mediator.Send(command, ct);
        _cacheInvalidator.Invalidate(id);
        return NoContent();
    }

    [HttpPost("{id:guid}/provision")]
    public async Task<IActionResult> Provision(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new ProvisionTenantCommand(id), ct);
        return Accepted(new { message = "Provisioning started." });
    }

    [HttpPost("{id:guid}/activate")]
    public async Task<IActionResult> Activate(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new ActivateTenantCommand(id), ct);
        _cacheInvalidator.Invalidate(id);
        return NoContent();
    }

    [HttpPost("{id:guid}/approve")]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
    {
        var tenant = await _db.Tenants.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (tenant is null) return NotFound(new { message = "Tenant not found." });

        tenant.Approve();
        await _db.SaveChangesAsync(ct);
        _cacheInvalidator.Invalidate(id);
        return Ok(new { success = true, status = tenant.Status });
    }

    [HttpPost("{id:guid}/pause")]
    public async Task<IActionResult> Pause(Guid id, [FromBody] PauseTenantRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
            return BadRequest(new { message = "A reason is required to pause a tenant." });

        var tenant = await _db.Tenants.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (tenant is null) return NotFound(new { message = "Tenant not found." });
        if (tenant.Status is TenantStatus.Suspended or TenantStatus.Decommissioned)
            return BadRequest(new { message = $"Cannot pause tenant in '{tenant.Status}' status." });

        tenant.Pause(request.Reason);
        await _db.SaveChangesAsync(ct);
        _cacheInvalidator.Invalidate(id);
        return Ok(new { success = true, status = tenant.Status });
    }

    [HttpPost("{id:guid}/suspend")]
    public async Task<IActionResult> Suspend(Guid id, [FromBody] SuspendTenantCommand command, CancellationToken ct)
    {
        if (id != command.TenantId)
            return BadRequest(new { message = "Route ID does not match body TenantId." });
        await _mediator.Send(command, ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/reactivate")]
    public async Task<IActionResult> Reactivate(Guid id, CancellationToken ct)
    {
        await _mediator.Send(new ReactivateTenantCommand(id), ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/terminate")]
    public async Task<IActionResult> Terminate(Guid id, [FromBody] TerminateTenantRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
            return BadRequest(new { message = "Termination reason is required." });

        var tenant = await _db.Tenants.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (tenant is null) return NotFound(new { message = "Tenant not found." });

        if (!string.Equals(request.ConfirmSlug?.Trim(), tenant.Slug, StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = $"Confirmation slug does not match '{tenant.Slug}'." });

        tenant.Decommission(request.Reason);
        await _db.SaveChangesAsync(ct);
        _cacheInvalidator.Invalidate(id);
        var revoked = await _sessionRevoker.RevokeAllForTenantAsync(id, ct);

        return Ok(new { success = true, status = tenant.Status, revokedSessions = revoked });
    }

    [HttpPut("{id:guid}/quotas")]
    public async Task<IActionResult> UpdateQuotas(Guid id, [FromBody] UpdateTenantQuotasRequest request, CancellationToken ct)
    {
        var tenant = await _db.Tenants.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (tenant is null) return NotFound(new { message = "Tenant not found." });

        tenant.UpdateQuotas(request.MaxUsers, request.MaxProjects, request.MaxStorageMb, request.ApiRequestsPerMinute);
        await _db.SaveChangesAsync(ct);
        _cacheInvalidator.Invalidate(id);
        return Ok(new
        {
            success = true,
            maxUsers = tenant.MaxUsers,
            maxProjects = tenant.MaxProjects,
            maxStorageMb = tenant.MaxStorageMb,
            apiRequestsPerMinute = tenant.ApiRequestsPerMinute
        });
    }

    [HttpPut("{id:guid}/branding")]
    public async Task<IActionResult> UpdateBranding(Guid id, [FromBody] UpdateTenantBrandingCommand command, CancellationToken ct)
    {
        if (id != command.TenantId)
            return BadRequest(new { message = "Route ID does not match body TenantId." });
        await _mediator.Send(command, ct);
        return NoContent();
    }

    [HttpPut("{id:guid}/subscription")]
    public async Task<IActionResult> UpdateSubscription(Guid id, [FromBody] UpdateSubscriptionCommand command, CancellationToken ct)
    {
        if (id != command.TenantId)
            return BadRequest(new { message = "Route ID does not match body TenantId." });
        await _mediator.Send(command, ct);
        _cacheInvalidator.Invalidate(id);
        return NoContent();
    }

    [HttpGet("{id:guid}/usage")]
    public async Task<IActionResult> GetUsage(Guid id, CancellationToken ct)
    {
        var result = await _mediator.Send(new GetTenantUsageQuery(id), ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}/provisioning")]
    public async Task<IActionResult> GetProvisioningStatus(Guid id, CancellationToken ct)
    {
        var result = await _mediator.Send(new GetProvisioningStatusQuery(id), ct);
        return Ok(result);
    }
}

public record PauseTenantRequest(string Reason);
public record TerminateTenantRequest(string ConfirmSlug, string Reason);
public record UpdateTenantQuotasRequest(int MaxUsers, int MaxProjects, int MaxStorageMb, int ApiRequestsPerMinute);
