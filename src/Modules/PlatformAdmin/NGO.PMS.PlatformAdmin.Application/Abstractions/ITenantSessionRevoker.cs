namespace NGO.PMS.PlatformAdmin.Application.Abstractions;

/// <summary>
/// Revokes active refresh tokens in identity.refresh_tokens for a tenant or user.
/// </summary>
public interface ITenantSessionRevoker
{
    Task<int> RevokeAllForTenantAsync(Guid tenantId, CancellationToken ct = default);
    Task<int> RevokeAllForUserAsync(Guid userId, CancellationToken ct = default);
}
