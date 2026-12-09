using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NGO.PMS.Notifications.Application.Abstractions;

namespace NGO.PMS.Notifications.Infrastructure.Security;

/// <summary>
/// AES-256-GCM envelope encryption for provider API keys and secrets at rest.
/// </summary>
public sealed class AesGcmSecretProtector : ISecretProtector
{
    private readonly byte[] _masterKey;

    public AesGcmSecretProtector(IConfiguration configuration, ILogger<AesGcmSecretProtector> logger)
    {
        var rawKey = configuration["NotificationVault:MasterKey"];
        if (string.IsNullOrWhiteSpace(rawKey))
        {
            rawKey = configuration["JwtSettings:SecretKey"] ?? "EthelPMS-Dev-Fallback-Vault-Key-Change-In-Production";
            logger.LogWarning("NotificationVault:MasterKey is not configured; deriving vault key from fallback secret.");
        }

        _masterKey = SHA256.HashData(Encoding.UTF8.GetBytes(rawKey));
    }

    public string Encrypt(string plaintext)
    {
        if (string.IsNullOrEmpty(plaintext))
            return string.Empty;

        var nonce = RandomNumberGenerator.GetBytes(12);
        var plainBytes = Encoding.UTF8.GetBytes(plaintext);
        var cipherBytes = new byte[plainBytes.Length];
        var tag = new byte[16];

        using var aes = new AesGcm(_masterKey, 16);
        aes.Encrypt(nonce, plainBytes, cipherBytes, tag);

        var combined = new byte[12 + 16 + cipherBytes.Length];
        Buffer.BlockCopy(nonce, 0, combined, 0, 12);
        Buffer.BlockCopy(tag, 0, combined, 12, 16);
        Buffer.BlockCopy(cipherBytes, 0, combined, 28, cipherBytes.Length);
        return "v1:" + Convert.ToBase64String(combined);
    }

    public string Decrypt(string ciphertext)
    {
        if (string.IsNullOrWhiteSpace(ciphertext))
            return string.Empty;

        var payload = ciphertext.StartsWith("v1:", StringComparison.Ordinal)
            ? ciphertext[3..]
            : ciphertext;

        var combined = Convert.FromBase64String(payload);
        if (combined.Length < 28)
            throw new CryptographicException("Encrypted secret payload is corrupted.");

        var nonce = combined[..12];
        var tag = combined[12..28];
        var cipherBytes = combined[28..];
        var plainBytes = new byte[cipherBytes.Length];

        using var aes = new AesGcm(_masterKey, 16);
        aes.Decrypt(nonce, cipherBytes, tag, plainBytes);
        return Encoding.UTF8.GetString(plainBytes);
    }

    public string GetLast4(string secret)
    {
        if (string.IsNullOrWhiteSpace(secret)) return "****";
        var trimmed = secret.Trim();
        return trimmed.Length <= 4 ? "****" : trimmed[^4..];
    }
}
