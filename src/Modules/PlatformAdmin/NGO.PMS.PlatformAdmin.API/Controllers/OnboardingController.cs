using System.Text.RegularExpressions;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using NGO.PMS.PlatformAdmin.Application;
using NGO.PMS.PlatformAdmin.Application.Abstractions;
using NGO.PMS.PlatformAdmin.Domain.Constants;
using NGO.PMS.PlatformAdmin.Domain.Entities;
using Npgsql;

namespace NGO.PMS.PlatformAdmin.API.Controllers;

[ApiController]
[Route("api/v1/onboarding")]
[AllowAnonymous]
[EnableRateLimiting("onboarding")]
public sealed partial class OnboardingController : ControllerBase
{
    private static readonly HashSet<string> ReservedSlugs = new(StringComparer.OrdinalIgnoreCase)
    {
        "admin", "api", "app", "auth", "console", "health", "login", "onboarding",
        "platform", "register", "signup", "support", "system", "www"
    };

    private static readonly Guid DefaultFreePackageId = Guid.Parse("b0000000-0000-4000-8000-000000000001");

    private readonly IPlatformDbContext _db;
    private readonly IActivationKeyService _keyService;
    private readonly IBrevoEmailClient _brevo;
    private readonly ITenantProvisioningService _provisioning;
    private readonly IConfiguration _config;

    public OnboardingController(
        IPlatformDbContext db,
        IActivationKeyService keyService,
        IBrevoEmailClient brevo,
        ITenantProvisioningService provisioning,
        IConfiguration config)
    {
        _db = db;
        _keyService = keyService;
        _brevo = brevo;
        _provisioning = provisioning;
        _config = config;
    }

    [HttpGet("config")]
    public async Task<IActionResult> GetConfig(CancellationToken ct)
    {
        var policy = await _db.TrialPolicies.AsNoTracking().FirstOrDefaultAsync(ct)
            ?? TrialPolicy.CreateDefault();

        var allowedSet = policy.AllowedTrialModules.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var modules = PlatformModules.Catalog
            .Where(m => m.IsLockedCore || allowedSet.Contains(m.Slug))
            .ToList();

        return Ok(new
        {
            selfRegistrationEnabled = policy.SelfRegistrationEnabled,
            defaultTrialDays = policy.DefaultTrialDays,
            trialMaxUsers = policy.TrialMaxUsers,
            trialMaxProjects = policy.TrialMaxProjects,
            activationKeyTtlMinutes = policy.ActivationKeyTtlMinutes,
            modules,
            presets = PlatformModules.Presets
        });
    }

    [HttpGet("check-slug")]
    public async Task<IActionResult> CheckSlug([FromQuery] string slug, CancellationToken ct)
    {
        var normalized = NormalizeSlug(slug);
        if (normalized.Length < 3)
        {
            return Ok(new
            {
                available = false,
                normalizedSlug = normalized,
                suggestions = Array.Empty<string>()
            });
        }

        var available = await IsSlugAvailableAsync(normalized, ct);
        var suggestions = available
            ? Array.Empty<string>()
            : new[] { $"{normalized}-et", $"{normalized}-ngo", $"{normalized}-{DateTime.UtcNow.Year}" };

        return Ok(new { available, normalizedSlug = normalized, suggestions });
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterTenantRequest request, CancellationToken ct)
    {
        var policy = await _db.TrialPolicies.AsNoTracking().FirstOrDefaultAsync(ct)
            ?? TrialPolicy.CreateDefault();

        if (!policy.SelfRegistrationEnabled)
            return StatusCode(403, new { code = "SELF_REGISTRATION_DISABLED", message = "Self-service registration is currently paused." });

        var normalizedSlug = NormalizeSlug(request.Slug);
        if (normalizedSlug.Length < 3 || normalizedSlug.Length > 50)
            return BadRequest(new { code = "INVALID_SLUG", message = "Workspace slug must be 3–50 lowercase letters, numbers, or hyphens." });

        if (!await IsSlugAvailableAsync(normalizedSlug, ct))
            return Conflict(new { code = "SLUG_TAKEN", message = $"Workspace URL '{normalizedSlug}' is already in use." });

        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
            return BadRequest(new { code = "WEAK_PASSWORD", message = "Password must be at least 8 characters long." });

        var email = request.AdminEmail.Trim().ToLowerInvariant();
        if (await IsEmailRegisteredAsync(email, ct))
            return Conflict(new { code = "EMAIL_EXISTS", message = "An account with this email address already exists." });

        var packageId = await _db.SubscriptionPackages
            .AsNoTracking()
            .OrderBy(p => p.PriceMonthlyUsd)
            .Select(p => p.Id)
            .FirstOrDefaultAsync(ct);
        if (packageId == Guid.Empty) packageId = DefaultFreePackageId;

        var passwordHash = _keyService.HashPassword(request.Password);
        var tenant = PlatformTenant.CreateSelfRegistered(
            name: request.OrganizationName,
            slug: normalizedSlug,
            organizationType: request.OrganizationType ?? "LocalNGO",
            countryCode: request.CountryCode ?? "ETH",
            defaultCurrency: request.DefaultCurrency ?? "ETB",
            calendarPreference: request.CalendarPreference,
            timezone: request.Timezone ?? "Africa/Addis_Ababa",
            headOfficeName: request.HeadOfficeName ?? "Head Office",
            adminFirstName: request.AdminFirstName,
            adminLastName: request.AdminLastName,
            adminEmail: email,
            adminPhone: request.AdminPhone,
            adminJobTitle: request.AdminJobTitle,
            passwordHash: passwordHash,
            defaultPackageId: packageId,
            trialMaxUsers: policy.TrialMaxUsers,
            trialMaxProjects: policy.TrialMaxProjects,
            defaultLockMode: policy.DefaultLockMode);

        _db.Tenants.Add(tenant);

        // Save selected modules + locked core modules
        var allowedSet = policy.AllowedTrialModules.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var chosenModules = (request.SelectedModules ?? [])
            .Where(m => PlatformModules.IsValid(m) && allowedSet.Contains(m))
            .Concat(PlatformModules.CoreLocked)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        foreach (var mod in chosenModules)
        {
            _db.TenantModules.Add(new TenantModule
            {
                TenantId = tenant.Id,
                ModuleName = mod,
                IsEnabled = true,
                EnabledAt = DateTimeOffset.UtcNow
            });
        }

        await _db.SaveChangesAsync(ct);

        var issued = await _keyService.IssueKeyAsync(tenant.Id, email, policy.ActivationKeyTtlMinutes, ct);
        var registrationToken = _keyService.CreateSignedToken(tenant.Id, "register", TimeSpan.FromHours(24));

        var frontendOrigin = _config.GetSection("Cors:AllowedOrigins").Get<string[]>()?.FirstOrDefault()
            ?? "http://localhost:4200";
        var activationUrl = $"{frontendOrigin.TrimEnd('/')}/onboarding?token={Uri.EscapeDataString(registrationToken)}&key={Uri.EscapeDataString(issued.PlaintextKey)}";

        var messageId = await _brevo.SendActivationKeyEmailAsync(
            email,
            $"{request.AdminFirstName} {request.AdminLastName}".Trim(),
            tenant.Name,
            issued.PlaintextKey,
            activationUrl,
            policy.ActivationKeyTtlMinutes,
            ct);

        if (!string.IsNullOrEmpty(messageId))
        {
            var keyEntity = await _db.ActivationKeys.FirstOrDefaultAsync(k => k.Id == issued.KeyId, ct);
            keyEntity?.SetBrevoMessageId(messageId);
            await _db.SaveChangesAsync(ct);
        }

        return StatusCode(201, new
        {
            registrationToken,
            maskedEmail = MaskEmail(email),
            expiresAtUtc = issued.ExpiresAtUtc,
            resendAvailableAtUtc = issued.ResendAvailableAtUtc
        });
    }

    [HttpPost("verify-activation")]
    public async Task<IActionResult> VerifyActivation([FromBody] VerifyActivationRequest request, CancellationToken ct)
    {
        if (!_keyService.TryValidateSignedToken(request.RegistrationToken, "register", out var tenantId))
            return BadRequest(new { code = "INVALID_REGISTRATION_TOKEN", message = "Registration session is invalid or expired." });

        var remoteIp = HttpContext.Connection.RemoteIpAddress?.ToString();
        var result = await _keyService.VerifyAndConsumeAsync(tenantId, request.ActivationKey, remoteIp, ct);
        if (!result.Success)
        {
            var statusCode = result.ErrorCode is "ACTIVATION_KEY_EXPIRED" or "KEY_REVOKED_MAX_ATTEMPTS"
                ? StatusCodes.Status410Gone
                : StatusCodes.Status400BadRequest;
            return StatusCode(statusCode, new { code = result.ErrorCode, message = result.ErrorMessage });
        }

        var tenant = await _db.Tenants.FirstOrDefaultAsync(t => t.Id == tenantId, ct);
        if (tenant is null)
            return NotFound(new { code = "TENANT_NOT_FOUND", message = "Tenant registration not found." });

        tenant.StartProvisioning();
        await _db.SaveChangesAsync(ct);

        await _provisioning.ProvisionAsync(tenantId, ct);

        var statusToken = _keyService.CreateSignedToken(tenantId, "status", TimeSpan.FromHours(1));
        return Ok(new
        {
            tenantId,
            status = TenantStatus.Trial,
            statusToken
        });
    }

    [HttpPost("resend-key")]
    public async Task<IActionResult> ResendKey([FromBody] ResendKeyRequest request, CancellationToken ct)
    {
        if (!_keyService.TryValidateSignedToken(request.RegistrationToken, "register", out var tenantId))
            return BadRequest(new { code = "INVALID_REGISTRATION_TOKEN", message = "Registration session is invalid or expired." });

        if (!await _keyService.CanResendAsync(tenantId, ct))
            return StatusCode(429, new { code = "RESEND_COOLDOWN", message = "Please wait 60 seconds before requesting another activation key (max 3 per hour)." });

        var tenant = await _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId, ct);
        if (tenant is null || tenant.Status != TenantStatus.PendingActivation)
            return BadRequest(new { code = "ALREADY_ACTIVATED", message = "This workspace is already activated or unavailable." });

        var policy = await _db.TrialPolicies.AsNoTracking().FirstOrDefaultAsync(ct)
            ?? TrialPolicy.CreateDefault();

        var issued = await _keyService.IssueKeyAsync(tenant.Id, tenant.AdminEmail, policy.ActivationKeyTtlMinutes, ct);
        var frontendOrigin = _config.GetSection("Cors:AllowedOrigins").Get<string[]>()?.FirstOrDefault()
            ?? "http://localhost:4200";
        var activationUrl = $"{frontendOrigin.TrimEnd('/')}/onboarding?token={Uri.EscapeDataString(request.RegistrationToken)}&key={Uri.EscapeDataString(issued.PlaintextKey)}";

        var messageId = await _brevo.SendActivationKeyEmailAsync(
            tenant.AdminEmail,
            $"{tenant.AdminFirstName} {tenant.AdminLastName}".Trim(),
            tenant.Name,
            issued.PlaintextKey,
            activationUrl,
            policy.ActivationKeyTtlMinutes,
            ct);

        if (!string.IsNullOrEmpty(messageId))
        {
            var keyEntity = await _db.ActivationKeys.FirstOrDefaultAsync(k => k.Id == issued.KeyId, ct);
            keyEntity?.SetBrevoMessageId(messageId);
            await _db.SaveChangesAsync(ct);
        }

        return Ok(new
        {
            expiresAtUtc = issued.ExpiresAtUtc,
            resendAvailableAtUtc = issued.ResendAvailableAtUtc
        });
    }

    [HttpGet("status/{statusToken}")]
    public async Task<IActionResult> GetProvisioningStatus(string statusToken, CancellationToken ct)
    {
        if (!_keyService.TryValidateSignedToken(statusToken, "status", out var tenantId))
            return BadRequest(new { code = "INVALID_STATUS_TOKEN", message = "Status token is invalid or expired." });

        var tenant = await _db.Tenants.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tenantId, ct);
        if (tenant is null)
            return NotFound();

        var steps = await _db.ProvisioningLogs
            .AsNoTracking()
            .Where(l => l.TenantId == tenantId)
            .OrderBy(l => l.StartedAt)
            .Select(l => new { l.Step, l.Status, l.CompletedAt, l.Message })
            .ToListAsync(ct);

        var ready = tenant.Status is TenantStatus.Trial or TenantStatus.Active;
        return Ok(new
        {
            status = tenant.Status,
            slug = tenant.Slug,
            trialEndsAt = tenant.TrialEndsAt,
            steps,
            readyToSignIn = ready
        });
    }

    private async Task<bool> IsSlugAvailableAsync(string normalizedSlug, CancellationToken ct)
    {
        if (ReservedSlugs.Contains(normalizedSlug))
            return false;

        var existsInPlatform = await _db.Tenants.AsNoTracking().AnyAsync(t => t.Slug == normalizedSlug, ct);
        if (existsInPlatform) return false;

        var connStr = _config.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrWhiteSpace(connStr))
        {
            await using var conn = new NpgsqlConnection(connStr);
            var existsInIdentity = await conn.ExecuteScalarAsync<bool>(
                "SELECT EXISTS(SELECT 1 FROM identity.organizations WHERE LOWER(slug) = @Slug AND is_deleted = false)",
                new { Slug = normalizedSlug });
            if (existsInIdentity) return false;
        }

        return true;
    }

    private async Task<bool> IsEmailRegisteredAsync(string email, CancellationToken ct)
    {
        var existsInPlatform = await _db.Tenants.AsNoTracking().AnyAsync(t => t.AdminEmail == email, ct);
        if (existsInPlatform) return true;

        var connStr = _config.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrWhiteSpace(connStr))
        {
            await using var conn = new NpgsqlConnection(connStr);
            return await conn.ExecuteScalarAsync<bool>(
                "SELECT EXISTS(SELECT 1 FROM identity.users WHERE LOWER(email) = @Email AND is_deleted = false)",
                new { Email = email });
        }

        return false;
    }

    private static string NormalizeSlug(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        var lowered = raw.Trim().ToLowerInvariant();
        var cleaned = SlugCleanRegex().Replace(lowered, "-").Trim('-');
        return MultiDashRegex().Replace(cleaned, "-");
    }

    private static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        if (at <= 1) return email;
        return $"{email[0]}***{email[(at - 1)..]}";
    }

    [GeneratedRegex("[^a-z0-9-]")]
    private static partial Regex SlugCleanRegex();

    [GeneratedRegex("-{2,}")]
    private static partial Regex MultiDashRegex();
}

public sealed record RegisterTenantRequest(
    string OrganizationName,
    string Slug,
    string? OrganizationType,
    string? CountryCode,
    string? DefaultCurrency,
    short CalendarPreference,
    string? Timezone,
    string? HeadOfficeName,
    string AdminFirstName,
    string AdminLastName,
    string AdminEmail,
    string? AdminPhone,
    string? AdminJobTitle,
    string Password,
    string[]? SelectedModules);

public sealed record VerifyActivationRequest(string RegistrationToken, string ActivationKey);
public sealed record ResendKeyRequest(string RegistrationToken);
