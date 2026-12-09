namespace NGO.PMS.Notifications.Application.Abstractions;

/// <summary>
/// Encrypts and decrypts high-value provider API keys using AES-256-GCM.
/// </summary>
public interface ISecretProtector
{
    string Encrypt(string plaintext);
    string Decrypt(string ciphertext);
    string GetLast4(string secret);
}
