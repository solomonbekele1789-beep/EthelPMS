using Dapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NGO.PMS.PlatformAdmin.Application.Abstractions;
using Npgsql;

namespace NGO.PMS.PlatformAdmin.Infrastructure.Services;

public sealed class TenantSessionRevoker(
    IConfiguration configuration,
    ILogger<TenantSessionRevoker> logger) : ITenantSessionRevoker
{
    public async Task<int> RevokeAllForTenantAsync(Guid tenantId, CancellationToken ct = default)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connStr)) return 0;

        try
        {
            await using var conn = new NpgsqlConnection(connStr);
            return await conn.ExecuteAsync(
                """
                UPDATE identity.refresh_tokens rt
                SET revoked_at = NOW()
                FROM identity.users u
                WHERE rt.user_id = u.id
                  AND u.organization_id = @TenantId
                  AND rt.revoked_at IS NULL
                """,
                new { TenantId = tenantId });
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not revoke refresh tokens for tenant {TenantId}", tenantId);
            return 0;
        }
    }

    public async Task<int> RevokeAllForUserAsync(Guid userId, CancellationToken ct = default)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connStr)) return 0;

        try
        {
            await using var conn = new NpgsqlConnection(connStr);
            return await conn.ExecuteAsync(
                """
                UPDATE identity.refresh_tokens
                SET revoked_at = NOW()
                WHERE user_id = @UserId
                  AND revoked_at IS NULL
                """,
                new { UserId = userId });
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not revoke refresh tokens for user {UserId}", userId);
            return 0;
        }
    }
}
