using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Dapper;
using Microsoft.Extensions.Configuration;
using NGO.PMS.PlatformAdmin.Application.Abstractions;
using NGO.PMS.SharedKernel.Exceptions;
using Npgsql;

namespace NGO.PMS.PlatformAdmin.Infrastructure.Services;

/// <summary>
/// Issues short-lived (15-minute), HMAC-SHA256 signed JWTs for audited SuperAdmin support impersonation
/// and records an immutable row in audit.audit_logs.
/// </summary>
public sealed class SupportImpersonationService(IConfiguration configuration) : ISupportImpersonationService
{
    public async Task<ImpersonationTokenResult> IssueImpersonationTokenAsync(
        Guid tenantId,
        Guid targetUserId,
        Guid superAdminId,
        string superAdminEmail,
        string reason,
        string? ipAddress,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(reason))
            throw new BusinessRuleException("A support reason is required to impersonate a tenant administrator.");

        var connStr = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection not configured.");

        var jwtSection = configuration.GetSection("JwtSettings");
        var secretKey = jwtSection["SecretKey"]
            ?? throw new InvalidOperationException("JwtSettings:SecretKey not configured.");
        var issuer = jwtSection["Issuer"] ?? "EthelPMS";
        var audience = jwtSection["Audience"] ?? "EthelPMS";

        await using var conn = new NpgsqlConnection(connStr);

        var tenant = await conn.QueryFirstOrDefaultAsync<TenantLookupRow>(
            "SELECT id AS Id, slug AS Slug, status AS Status FROM platform.tenants WHERE id = @TenantId AND is_deleted = false",
            new { TenantId = tenantId })
            ?? throw new NotFoundException("Tenant", tenantId);

        var user = await conn.QueryFirstOrDefaultAsync<TargetUserRow>(
            """
            SELECT id AS Id, email AS Email, first_name AS FirstName, last_name AS LastName, is_active AS IsActive
            FROM identity.users
            WHERE id = @UserId AND organization_id = @TenantId AND is_deleted = false
            """,
            new { UserId = targetUserId, TenantId = tenantId })
            ?? throw new NotFoundException("TenantUser", targetUserId);

        if (!user.IsActive)
            throw new BusinessRuleException("Cannot impersonate an inactive user account.");

        var roles = (await conn.QueryAsync<string>(
            """
            SELECT r.name
            FROM identity.user_roles ur
            JOIN identity.roles r ON r.id = ur.role_id
            WHERE ur.user_id = @UserId AND r.is_deleted = false
            """,
            new { UserId = targetUserId })).ToArray();

        if (roles.Length == 0)
            roles = ["Organization Admin"];

        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddMinutes(15);

        var header = new Dictionary<string, object>
        {
            ["alg"] = "HS256",
            ["typ"] = "JWT"
        };

        var payload = new Dictionary<string, object>
        {
            ["sub"] = user.Id.ToString(),
            ["email"] = user.Email,
            ["name"] = $"{user.FirstName} {user.LastName}".Trim(),
            ["tenant_id"] = tenant.Id.ToString(),
            ["org_id"] = tenant.Id.ToString(),
            ["roles"] = roles.Length == 1 ? roles[0] : roles,
            ["impersonated_by"] = superAdminId.ToString(),
            ["impersonated_by_email"] = superAdminEmail,
            ["impersonation"] = "true",
            ["jti"] = Guid.NewGuid().ToString(),
            ["iss"] = issuer,
            ["aud"] = audience,
            ["iat"] = now.ToUnixTimeSeconds(),
            ["nbf"] = now.ToUnixTimeSeconds(),
            ["exp"] = expiresAt.ToUnixTimeSeconds()
        };

        var token = SignHs256(header, payload, secretKey);

        // Write immutable audit record
        var auditPayload = JsonSerializer.Serialize(new
        {
            action = "SUPPORT_IMPERSONATION",
            target_user_id = user.Id,
            target_email = user.Email,
            tenant_id = tenant.Id,
            tenant_slug = tenant.Slug,
            reason = reason.Trim(),
            expires_at = expiresAt
        });

        await conn.ExecuteAsync(
            """
            INSERT INTO audit.audit_logs
                (table_name, schema_name, entity_id, operation, new_values, user_id, user_email, organization_id, ip_address, timestamp)
            VALUES
                ('users', 'identity', @EntityId, 'IMPERSONAT', @NewValues::jsonb, @ActorId, @ActorEmail, @OrgId, @Ip, NOW())
            """,
            new
            {
                EntityId = user.Id.ToString(),
                NewValues = auditPayload,
                ActorId = superAdminId,
                ActorEmail = superAdminEmail,
                OrgId = tenant.Id,
                Ip = ipAddress
            });

        return new ImpersonationTokenResult(token, expiresAt, user.Id, user.Email, tenant.Id, tenant.Slug);
    }

    private static string SignHs256(Dictionary<string, object> header, Dictionary<string, object> payload, string secret)
    {
        var headerJson = JsonSerializer.SerializeToUtf8Bytes(header);
        var payloadJson = JsonSerializer.SerializeToUtf8Bytes(payload);
        var headerB64 = Base64UrlEncode(headerJson);
        var payloadB64 = Base64UrlEncode(payloadJson);
        var signingInput = $"{headerB64}.{payloadB64}";

        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var signature = hmac.ComputeHash(Encoding.UTF8.GetBytes(signingInput));
        return $"{signingInput}.{Base64UrlEncode(signature)}";
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private sealed record TenantLookupRow(Guid Id, string Slug, string Status);
    private sealed record TargetUserRow(Guid Id, string Email, string FirstName, string LastName, bool IsActive);
}
