namespace NGO.PMS.PlatformAdmin.Application.Abstractions;

public record ImpersonationTokenResult(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    Guid TargetUserId,
    string TargetEmail,
    Guid TenantId,
    string TenantSlug);

public interface ISupportImpersonationService
{
    Task<ImpersonationTokenResult> IssueImpersonationTokenAsync(
        Guid tenantId,
        Guid targetUserId,
        Guid superAdminId,
        string superAdminEmail,
        string reason,
        string? ipAddress,
        CancellationToken ct = default);
}
