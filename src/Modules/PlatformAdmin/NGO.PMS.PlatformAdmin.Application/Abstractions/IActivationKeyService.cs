namespace NGO.PMS.PlatformAdmin.Application.Abstractions;

public sealed record IssuedActivationKey(
    Guid KeyId,
    string PlaintextKey,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset ResendAvailableAtUtc);

public sealed record ActivationConsumeResult(
    bool Success,
    string? ErrorCode = null,
    string? ErrorMessage = null);

public interface IActivationKeyService
{
    Task<IssuedActivationKey> IssueKeyAsync(
        Guid tenantId,
        string email,
        int ttlMinutes,
        CancellationToken ct = default);

    Task<ActivationConsumeResult> VerifyAndConsumeAsync(
        Guid tenantId,
        string plaintextKey,
        string? remoteIp,
        CancellationToken ct = default);

    Task<bool> CanResendAsync(Guid tenantId, CancellationToken ct = default);
    Task RevokeAllActiveAsync(Guid tenantId, CancellationToken ct = default);

    string CreateSignedToken(Guid tenantId, string purpose, TimeSpan ttl);
    bool TryValidateSignedToken(string token, string expectedPurpose, out Guid tenantId);
    string HashPassword(string plaintextPassword);
}
