using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using NGO.PMS.PlatformAdmin.Application;
using NGO.PMS.PlatformAdmin.Application.Abstractions;
using NGO.PMS.PlatformAdmin.Domain.Constants;
using NGO.PMS.PlatformAdmin.Domain.Entities;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.PlatformAdmin.API.Controllers;

[ApiController]
[Route("api/v1/platform")]
[Authorize(Policy = "SuperAdmin")]
public sealed class TrialManagementController : ControllerBase
{
    private readonly IPlatformDbContext _db;
    private readonly IActivationKeyService _keyService;
    private readonly IBrevoEmailClient _brevo;
    private readonly ITenantCacheInvalidator _cacheInvalidator;
    private readonly ICurrentUserService _currentUser;
    private readonly IConfiguration _config;

    public TrialManagementController(
        IPlatformDbContext db,
        IActivationKeyService keyService,
        IBrevoEmailClient brevo,
        ITenantCacheInvalidator cacheInvalidator,
        ICurrentUserService currentUser,
        IConfiguration config)
    {
        _db = db;
        _keyService = keyService;
        _brevo = brevo;
        _cacheInvalidator = cacheInvalidator;
        _currentUser = currentUser;
        _config = config;
    }

    [HttpGet("trial-policy")]
    public async Task<IActionResult> GetTrialPolicy(CancellationToken ct)
    {
        var policy = await _db.TrialPolicies.AsNoTracking().FirstOrDefaultAsync(ct)
            ?? TrialPolicy.CreateDefault();
        return Ok(policy);
    }

    [HttpPut("trial-policy")]
    public async Task<IActionResult> UpdateTrialPolicy([FromBody] UpdateTrialPolicyRequest request, CancellationToken ct)
    {
        var policy = await _db.TrialPolicies.FirstOrDefaultAsync(ct);
        if (policy is null)
        {
            policy = TrialPolicy.CreateDefault();
            _db.TrialPolicies.Add(policy);
        }

        policy.Update(
            request.SelfRegistrationEnabled,
            request.RequireSuperAdminReview,
            request.DefaultTrialDays,
            request.TrialMaxUsers,
            request.TrialMaxProjects,
            request.TrialMaxStorageMb,
            request.ActivationKeyTtlMinutes,
            request.DefaultLockMode,
            request.AllowedTrialModules,
            _currentUser.Email);

        await _db.SaveChangesAsync(ct);
        return Ok(policy);
    }

    [HttpPost("tenants/{id:guid}/trial/extend")]
    public async Task<IActionResult> ExtendTrial(Guid id, [FromBody] ExtendTrialRequest request, CancellationToken ct)
    {
        var tenant = await _db.Tenants.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (tenant is null) return NotFound();

        tenant.ExtendTrial(request.AdditionalDays);
        await _db.SaveChangesAsync(ct);
        _cacheInvalidator.Invalidate(tenant.Id);

        return Ok(new { tenant.Id, tenant.Status, tenant.TrialEndsAt, tenant.TrialExtendedCount });
    }

    [HttpPost("tenants/{id:guid}/trial/convert")]
    public async Task<IActionResult> ConvertTrial(Guid id, [FromBody] ConvertTrialRequest request, CancellationToken ct)
    {
        var tenant = await _db.Tenants.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (tenant is null) return NotFound();

        var package = await _db.SubscriptionPackages.AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == request.SubscriptionPackageId, ct);
        if (package is null) return BadRequest(new { message = "Subscription package not found." });

        tenant.ConvertTrialToActive(package.Id, package.MaxUsers, package.MaxProjects);
        await _db.SaveChangesAsync(ct);
        _cacheInvalidator.Invalidate(tenant.Id);

        return Ok(new { tenant.Id, tenant.Status, tenant.SubscriptionPackageId, tenant.MaxUsers, tenant.MaxProjects });
    }

    [HttpPut("tenants/{id:guid}/trial/lock-mode")]
    public async Task<IActionResult> SetLockMode(Guid id, [FromBody] SetLockModeRequest request, CancellationToken ct)
    {
        var tenant = await _db.Tenants.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (tenant is null) return NotFound();

        tenant.SetTrialLockMode(request.LockMode);
        await _db.SaveChangesAsync(ct);
        _cacheInvalidator.Invalidate(tenant.Id);

        return Ok(new { tenant.Id, tenant.TrialLockMode });
    }

    [HttpPost("tenants/{id:guid}/activation/resend")]
    public async Task<IActionResult> ResendActivation(Guid id, CancellationToken ct)
    {
        var tenant = await _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, ct);
        if (tenant is null) return NotFound();
        if (tenant.Status != TenantStatus.PendingActivation)
            return BadRequest(new { message = "Tenant is not in PendingActivation state." });

        var policy = await _db.TrialPolicies.AsNoTracking().FirstOrDefaultAsync(ct)
            ?? TrialPolicy.CreateDefault();

        var issued = await _keyService.IssueKeyAsync(tenant.Id, tenant.AdminEmail, policy.ActivationKeyTtlMinutes, ct);
        var regToken = _keyService.CreateSignedToken(tenant.Id, "register", TimeSpan.FromHours(24));
        var frontendOrigin = _config.GetSection("Cors:AllowedOrigins").Get<string[]>()?.FirstOrDefault()
            ?? "http://localhost:4200";
        var activationUrl = $"{frontendOrigin.TrimEnd('/')}/onboarding?token={Uri.EscapeDataString(regToken)}&key={Uri.EscapeDataString(issued.PlaintextKey)}";

        await _brevo.SendActivationKeyEmailAsync(
            tenant.AdminEmail,
            $"{tenant.AdminFirstName} {tenant.AdminLastName}".Trim(),
            tenant.Name,
            issued.PlaintextKey,
            activationUrl,
            policy.ActivationKeyTtlMinutes,
            ct);

        return Ok(new { tenant.Id, issued.ExpiresAtUtc });
    }

    [HttpPost("tenants/{id:guid}/activation/revoke")]
    public async Task<IActionResult> RevokeActivation(Guid id, CancellationToken ct)
    {
        var tenant = await _db.Tenants.FirstOrDefaultAsync(t => t.Id == id, ct);
        if (tenant is null) return NotFound();

        await _keyService.RevokeAllActiveAsync(tenant.Id, ct);
        if (tenant.Status == TenantStatus.PendingActivation)
        {
            _db.Tenants.Remove(tenant);
            await _db.SaveChangesAsync(ct);
        }

        _cacheInvalidator.Invalidate(id);
        return NoContent();
    }
}

public sealed record UpdateTrialPolicyRequest(
    bool SelfRegistrationEnabled,
    bool RequireSuperAdminReview,
    int DefaultTrialDays,
    int TrialMaxUsers,
    int TrialMaxProjects,
    int TrialMaxStorageMb,
    int ActivationKeyTtlMinutes,
    string DefaultLockMode,
    string[] AllowedTrialModules);

public sealed record ExtendTrialRequest(int AdditionalDays, string? Reason);
public sealed record ConvertTrialRequest(Guid SubscriptionPackageId);
public sealed record SetLockModeRequest(string LockMode);
