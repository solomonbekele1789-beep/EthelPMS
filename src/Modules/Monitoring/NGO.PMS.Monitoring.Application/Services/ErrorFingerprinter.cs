using System.Security.Cryptography;
using System.Text;

namespace NGO.PMS.Monitoring.Application.Services;

public static class ErrorFingerprinter
{
    public static string Compute(string? exceptionType, string module, string? endpoint)
    {
        var input = $"{exceptionType ?? "unknown"}|{module}|{endpoint ?? string.Empty}";
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(input));
        return Convert.ToHexString(hash)[..32].ToLowerInvariant();
    }
}
