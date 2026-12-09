namespace NGO.PMS.PlatformAdmin.Domain.Entities;

public sealed class TenantActivationKey
{
    public Guid Id { get; private set; }
    public Guid TenantId { get; private set; }
    public string KeySalt { get; private set; } = string.Empty;
    public string KeyHash { get; private set; } = string.Empty;
    public string IssuedToEmail { get; private set; } = string.Empty;
    public string? BrevoMessageId { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? ConsumedAt { get; private set; }
    public string? ConsumedIp { get; private set; }
    public DateTimeOffset? RevokedAt { get; private set; }
    public int FailedAttempts { get; private set; }
    public int MaxAttempts { get; private set; } = 5;
    public DateTimeOffset CreatedAt { get; private set; }

    private TenantActivationKey() { }

    public static TenantActivationKey Create(
        Guid tenantId,
        string keySalt,
        string keyHash,
        string issuedToEmail,
        DateTimeOffset expiresAt,
        int maxAttempts = 5) =>
        new()
        {
            Id = Guid.NewGuid(),
            TenantId = tenantId,
            KeySalt = keySalt,
            KeyHash = keyHash,
            IssuedToEmail = issuedToEmail.ToLowerInvariant().Trim(),
            ExpiresAt = expiresAt,
            MaxAttempts = maxAttempts,
            CreatedAt = DateTimeOffset.UtcNow
        };

    public void SetBrevoMessageId(string? messageId) => BrevoMessageId = messageId;

    public void RecordFailedAttempt()
    {
        FailedAttempts++;
        if (FailedAttempts >= MaxAttempts)
            RevokedAt = DateTimeOffset.UtcNow;
    }

    public void Revoke() => RevokedAt = DateTimeOffset.UtcNow;
}
