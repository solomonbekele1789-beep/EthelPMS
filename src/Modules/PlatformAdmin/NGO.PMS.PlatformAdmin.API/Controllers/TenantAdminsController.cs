using System.Security.Claims;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using NGO.PMS.PlatformAdmin.Application.Abstractions;
using Npgsql;

namespace NGO.PMS.PlatformAdmin.API.Controllers;

[ApiController]
[Route("api/v1/platform/tenants/{tenantId:guid}/admins")]
[Authorize(Policy = "SuperAdmin")]
public class TenantAdminsController(
    IConfiguration configuration,
    ITenantSessionRevoker sessionRevoker,
    ISupportImpersonationService impersonationService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(Guid tenantId, CancellationToken ct)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var rows = await conn.QueryAsync<TenantAdminDto>(
            """
            SELECT u.id AS Id,
                   u.email AS Email,
                   u.first_name AS FirstName,
                   u.last_name AS LastName,
                   u.is_active AS IsActive,
                   u.failed_login_attempts AS FailedLoginAttempts,
                   u.created_at AS CreatedAt,
                   COALESCE(STRING_AGG(DISTINCT r.name, ', '), 'User') AS Roles
            FROM identity.users u
            LEFT JOIN identity.user_roles ur ON ur.user_id = u.id
            LEFT JOIN identity.roles r ON r.id = ur.role_id AND r.is_deleted = false
            WHERE u.organization_id = @TenantId
              AND u.is_deleted = false
            GROUP BY u.id, u.email, u.first_name, u.last_name, u.is_active, u.failed_login_attempts, u.created_at
            ORDER BY u.created_at ASC
            """,
            new { TenantId = tenantId });

        return Ok(rows);
    }

    [HttpPost]
    public async Task<IActionResult> Create(Guid tenantId, [FromBody] CreateTenantAdminRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Email) || string.IsNullOrWhiteSpace(request.TemporaryPassword))
            return BadRequest(new { message = "Email and temporary password are required." });

        if (request.TemporaryPassword.Length < 8)
            return BadRequest(new { message = "Temporary password must be at least 8 characters." });

        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var email = request.Email.Trim().ToLowerInvariant();
        var exists = await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM identity.users WHERE email = @Email AND is_deleted = false)",
            new { Email = email });

        if (exists)
            return Conflict(new { message = $"A user with email '{email}' already exists." });

        var userId = Guid.NewGuid();
        var hash = BCrypt.Net.BCrypt.HashPassword(request.TemporaryPassword, workFactor: 11);

        await conn.ExecuteAsync(
            """
            INSERT INTO identity.users
                (id, organization_id, email, first_name, last_name, password_hash, is_active, failed_login_attempts, created_at, updated_at, is_deleted)
            VALUES
                (@Id, @TenantId, @Email, @FirstName, @LastName, @Hash, true, 0, NOW(), NOW(), false)
            """,
            new
            {
                Id = userId,
                TenantId = tenantId,
                Email = email,
                FirstName = request.FirstName?.Trim() ?? "Tenant",
                LastName = request.LastName?.Trim() ?? "Admin",
                Hash = hash
            });

        var adminRoleId = await conn.ExecuteScalarAsync<Guid?>(
            "SELECT id FROM identity.roles WHERE organization_id = @TenantId AND name = 'Organization Admin' AND is_deleted = false LIMIT 1",
            new { TenantId = tenantId });

        if (adminRoleId.HasValue)
        {
            await conn.ExecuteAsync(
                "INSERT INTO identity.user_roles (user_id, role_id) VALUES (@UserId, @RoleId) ON CONFLICT DO NOTHING",
                new { UserId = userId, RoleId = adminRoleId.Value });
        }

        return Created(string.Empty, new { id = userId, email });
    }

    [HttpPost("{userId:guid}/unlock")]
    public async Task<IActionResult> Unlock(Guid tenantId, Guid userId, CancellationToken ct)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var rows = await conn.ExecuteAsync(
            """
            UPDATE identity.users
            SET failed_login_attempts = 0,
                is_active = true,
                updated_at = NOW()
            WHERE id = @UserId AND organization_id = @TenantId AND is_deleted = false
            """,
            new { UserId = userId, TenantId = tenantId });

        if (rows == 0) return NotFound(new { message = "Tenant user not found." });
        return Ok(new { success = true, message = "User account unlocked and activated." });
    }

    [HttpPost("{userId:guid}/reset-password")]
    public async Task<IActionResult> ResetPassword(
        Guid tenantId, Guid userId, [FromBody] ForcePasswordResetRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.NewPassword) || request.NewPassword.Length < 8)
            return BadRequest(new { message = "New password must be at least 8 characters." });

        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var hash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword, workFactor: 11);
        var rows = await conn.ExecuteAsync(
            """
            UPDATE identity.users
            SET password_hash = @Hash,
                failed_login_attempts = 0,
                updated_at = NOW()
            WHERE id = @UserId AND organization_id = @TenantId AND is_deleted = false
            """,
            new { Hash = hash, UserId = userId, TenantId = tenantId });

        if (rows == 0) return NotFound(new { message = "Tenant user not found." });
        var revoked = await sessionRevoker.RevokeAllForUserAsync(userId, ct);
        return Ok(new { success = true, revokedSessions = revoked });
    }

    [HttpPost("{userId:guid}/revoke-sessions")]
    public async Task<IActionResult> RevokeSessions(Guid tenantId, Guid userId, CancellationToken ct)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var exists = await conn.ExecuteScalarAsync<bool>(
            "SELECT EXISTS(SELECT 1 FROM identity.users WHERE id = @UserId AND organization_id = @TenantId AND is_deleted = false)",
            new { UserId = userId, TenantId = tenantId });

        if (!exists) return NotFound(new { message = "Tenant user not found." });

        var revoked = await sessionRevoker.RevokeAllForUserAsync(userId, ct);
        return Ok(new { success = true, revokedSessions = revoked });
    }

    [HttpPost("{userId:guid}/impersonate")]
    public async Task<IActionResult> Impersonate(
        Guid tenantId, Guid userId, [FromBody] ImpersonateUserRequest request, CancellationToken ct)
    {
        var actorIdClaim = User.FindFirstValue("sub");
        var actorId = Guid.TryParse(actorIdClaim, out var parsed) ? parsed : Guid.Empty;
        var actorEmail = User.FindFirstValue("email") ?? "superadmin@ethelpms.org";
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString();

        var result = await impersonationService.IssueImpersonationTokenAsync(
            tenantId, userId, actorId, actorEmail, request.Reason, ip, ct);

        return Ok(result);
    }
}

public record TenantAdminDto(
    Guid Id,
    string Email,
    string FirstName,
    string LastName,
    bool IsActive,
    int FailedLoginAttempts,
    DateTimeOffset CreatedAt,
    string Roles);

public record CreateTenantAdminRequest(string Email, string FirstName, string LastName, string TemporaryPassword);
public record ForcePasswordResetRequest(string NewPassword);
public record ImpersonateUserRequest(string Reason);
