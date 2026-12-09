using System.Security.Cryptography;
using System.Text;
using Dapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using NGO.PMS.PlatformAdmin.Application;
using NGO.PMS.PlatformAdmin.Application.Abstractions;
using NGO.PMS.PlatformAdmin.Domain.Entities;
using Npgsql;

namespace NGO.PMS.PlatformAdmin.Infrastructure.Services;

public sealed class ActivationKeyService : IActivationKeyService
{
    private const string CrockfordAlphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
    private readonly IPlatformDbContext _db;
    private readonly IConfiguration _config;

    public ActivationKeyService(IPlatformDbContext db, IConfiguration config)
    {
        _db = db;
        _config = config;
    }

    private string ConnectionString =>
        _config.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection not configured.");

    private byte[] SigningKey
    {
        get
        {
            var secret = _config["JwtSettings:SecretKey"];
            if (string.IsNullOrWhiteSpace(secret))
                secret = "ethelpms-dev-onboarding-hmac-signing-key-2026";
            return SHA256.HashData(Encoding.UTF8.GetBytes(secret));
        }
    }

    public async Task<IssuedActivationKey> IssueKeyAsync(
        Guid tenantId,
        string email,
        int ttlMinutes,
        CancellationToken ct = default)
    {
        await RevokeAllActiveAsync(tenantId, ct);

        var plaintextKey = GenerateCrockfordKey();
        var saltBytes = RandomNumberGenerator.GetBytes(16);
        var salt = Convert.ToHexString(saltBytes).ToLowerInvariant();
        var hash = ComputeHash(salt, NormalizeKey(plaintextKey));

        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddMinutes(Math.Clamp(ttlMinutes, 5, 1440));

        var entity = TenantActivationKey.Create(tenantId, salt, hash, email, expiresAt);
        _db.ActivationKeys.Add(entity);
        await _db.SaveChangesAsync(ct);

        return new IssuedActivationKey(entity.Id, plaintextKey, expiresAt, now.AddSeconds(60));
    }

    public async Task<ActivationConsumeResult> VerifyAndConsumeAsync(
        Guid tenantId,
        string plaintextKey,
        string? remoteIp,
        CancellationToken ct = default)
    {
        var normalized = NormalizeKey(plaintextKey);
        if (string.IsNullOrWhiteSpace(normalized))
            return new ActivationConsumeResult(false, "INVALID_KEY", "Activation key is required.");

        var activeKey = await _db.ActivationKeys
            .Where(k => k.TenantId == tenantId && k.ConsumedAt == null && k.RevokedAt == null)
            .OrderByDescending(k => k.CreatedAt)
            .FirstOrDefaultAsync(ct);

        if (activeKey is null)
            return new ActivationConsumeResult(false, "ACTIVATION_KEY_INVALID", "No active activation key found for this registration.");

        if (activeKey.ExpiresAt <= DateTimeOffset.UtcNow)
            return new ActivationConsumeResult(false, "ACTIVATION_KEY_EXPIRED", "This activation key has expired. Please request a new key.");

        if (activeKey.FailedAttempts >= activeKey.MaxAttempts)
        {
            activeKey.Revoke();
            await _db.SaveChangesAsync(ct);
            return new ActivationConsumeResult(false, "KEY_REVOKED_MAX_ATTEMPTS", "Maximum verification attempts exceeded. Please request a new key.");
        }

        var candidateHash = ComputeHash(activeKey.KeySalt, normalized);
        var matches = CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(candidateHash),
            Encoding.UTF8.GetBytes(activeKey.KeyHash));

        if (!matches)
        {
            activeKey.RecordFailedAttempt();
            await _db.SaveChangesAsync(ct);
            if (activeKey.RevokedAt.HasValue)
                return new ActivationConsumeResult(false, "KEY_REVOKED_MAX_ATTEMPTS", "Maximum verification attempts exceeded. Please request a new key.");
            return new ActivationConsumeResult(false, "ACTIVATION_KEY_MISMATCH", "Invalid activation key. Please check your email and try again.");
        }

        // Atomic single-use consumption to prevent concurrent double-activation races
        await using var conn = new NpgsqlConnection(ConnectionString);
        var consumedId = await conn.ExecuteScalarAsync<Guid?>(
            """
            UPDATE platform.tenant_activation_keys
            SET consumed_at = NOW(), consumed_ip = @Ip
            WHERE id = @KeyId
              AND tenant_id = @TenantId
              AND consumed_at IS NULL
              AND revoked_at IS NULL
              AND expires_at > NOW()
              AND failed_attempts < max_attempts
            RETURNING id
            """,
            new { KeyId = activeKey.Id, TenantId = tenantId, Ip = remoteIp });

        if (!consumedId.HasValue)
            return new ActivationConsumeResult(false, "ACTIVATION_KEY_ALREADY_USED", "This activation key has already been used or expired.");

        return new ActivationConsumeResult(true);
    }

    public async Task<bool> CanResendAsync(Guid tenantId, CancellationToken ct = default)
    {
        var oneHourAgo = DateTimeOffset.UtcNow.AddHours(-1);
        var recentKeys = await _db.ActivationKeys
            .AsNoTracking()
            .Where(k => k.TenantId == tenantId && k.CreatedAt >= oneHourAgo)
            .OrderByDescending(k => k.CreatedAt)
            .ToListAsync(ct);

        if (recentKeys.Count >= 4) // 1 initial + max 3 resends per hour
            return false;

        if (recentKeys.Count > 0 && recentKeys[0].CreatedAt > DateTimeOffset.UtcNow.AddSeconds(-60))
            return false;

        return true;
    }

    public async Task RevokeAllActiveAsync(Guid tenantId, CancellationToken ct = default)
    {
        var active = await _db.ActivationKeys
            .Where(k => k.TenantId == tenantId && k.ConsumedAt == null && k.RevokedAt == null)
            .ToListAsync(ct);

        foreach (var k in active)
            k.Revoke();

        if (active.Count > 0)
            await _db.SaveChangesAsync(ct);
    }

    public string CreateSignedToken(Guid tenantId, string purpose, TimeSpan ttl)
    {
        var exp = DateTimeOffset.UtcNow.Add(ttl).ToUnixTimeSeconds();
        var payload = $"{tenantId:N}|{purpose}|{exp}";
        var payloadB64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(payload))
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

        using var hmac = new HMACSHA256(SigningKey);
        var sig = hmac.ComputeHash(Encoding.UTF8.GetBytes(payloadB64));
        var sigB64 = Convert.ToBase64String(sig)
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

        return $"{payloadB64}.{sigB64}";
    }

    public bool TryValidateSignedToken(string token, string expectedPurpose, out Guid tenantId)
    {
        tenantId = Guid.Empty;
        if (string.IsNullOrWhiteSpace(token)) return false;

        var parts = token.Split('.');
        if (parts.Length != 2) return false;

        using var hmac = new HMACSHA256(SigningKey);
        var expectedSig = hmac.ComputeHash(Encoding.UTF8.GetBytes(parts[0]));
        var expectedSigB64 = Convert.ToBase64String(expectedSig)
            .TrimEnd('=').Replace('+', '-').Replace('/', '_');

        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(parts[1]),
                Encoding.UTF8.GetBytes(expectedSigB64)))
            return false;

        var padded = parts[0].Replace('-', '+').Replace('_', '/');
        padded = padded.PadRight(padded.Length + (4 - padded.Length % 4) % 4, '=');
        var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(padded));
        var fields = decoded.Split('|');
        if (fields.Length != 3) return false;

        if (!Guid.TryParseExact(fields[0], "N", out tenantId)) return false;
        if (!string.Equals(fields[1], expectedPurpose, StringComparison.Ordinal)) return false;
        if (!long.TryParse(fields[2], out var exp) || DateTimeOffset.UtcNow.ToUnixTimeSeconds() > exp)
            return false;

        return true;
    }

    public string HashPassword(string plaintextPassword) =>
        BCrypt.Net.BCrypt.HashPassword(plaintextPassword, workFactor: 12);

    private static string GenerateCrockfordKey()
    {
        var bytes = RandomNumberGenerator.GetBytes(12);
        var chars = new char[12];
        for (var i = 0; i < 12; i++)
            chars[i] = CrockfordAlphabet[bytes[i] % CrockfordAlphabet.Length];
        return $"ETHEL-{new string(chars, 0, 4)}-{new string(chars, 4, 4)}-{new string(chars, 8, 4)}";
    }

    private static string NormalizeKey(string key) =>
        new string(key.Trim().ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray());

    private static string ComputeHash(string salt, string normalizedKey)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes($"{salt}:{normalizedKey}"));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }
}
