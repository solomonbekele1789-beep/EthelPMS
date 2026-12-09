using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace NGO.PMS.Notifications.Infrastructure.Services;

public static partial class PhoneAndTextUtilities
{
    /// <summary>
    /// Normalizes Ethiopian (09..., 07..., 2519..., +2519...) and international phone numbers to E.164.
    /// </summary>
    public static string? NormalizeToE164(string? rawPhone, string defaultCountryCode = "251")
    {
        if (string.IsNullOrWhiteSpace(rawPhone)) return null;
        var cleaned = NonDigitPlusRegex().Replace(rawPhone.Trim(), string.Empty);
        if (string.IsNullOrWhiteSpace(cleaned)) return null;

        if (cleaned.StartsWith("00", StringComparison.Ordinal))
            cleaned = "+" + cleaned[2..];

        if (cleaned.StartsWith('+'))
        {
            var digits = cleaned[1..];
            return digits.Length is >= 8 and <= 15 && digits.All(char.IsDigit) ? "+" + digits : null;
        }

        if (cleaned.StartsWith('0') && cleaned.Length == 10 && (cleaned[1] == '9' || cleaned[1] == '7'))
            return $"+{defaultCountryCode}{cleaned[1..]}";

        if (cleaned.StartsWith(defaultCountryCode, StringComparison.Ordinal) && cleaned.Length == 12)
            return "+" + cleaned;

        if (cleaned.Length == 9 && (cleaned[0] == '9' || cleaned[0] == '7'))
            return $"+{defaultCountryCode}{cleaned}";

        return cleaned.Length is >= 8 and <= 15 && cleaned.All(char.IsDigit) ? "+" + cleaned : null;
    }

    /// <summary>
    /// Calculates SMS segment count (160/153 chars for GSM-7; 70/67 chars for Amharic/Unicode UCS-2).
    /// </summary>
    public static int CalculateSmsSegments(string text)
    {
        if (string.IsNullOrEmpty(text)) return 0;
        var isUnicode = text.Any(c => c > 127);
        if (isUnicode)
            return text.Length <= 70 ? 1 : (int)Math.Ceiling(text.Length / 67.0);
        return text.Length <= 160 ? 1 : (int)Math.Ceiling(text.Length / 153.0);
    }

    public static string MaskEmail(string email)
    {
        var at = email.IndexOf('@');
        if (at <= 1) return "***";
        var prefix = email[..Math.Min(2, at)];
        return $"{prefix}***{email[at..]}";
    }

    public static string MaskPhone(string phone)
    {
        if (phone.Length <= 6) return "****";
        return $"{phone[..6]}***{phone[^3..]}";
    }

    public static string BuildSimpleEmailHtml(string title, string body)
    {
        var safeTitle = WebUtility.HtmlEncode(title);
        var safeBody = WebUtility.HtmlEncode(body).Replace("\n", "<br/>");
        return $"""
            <div style="font-family:Arial,sans-serif;max-width:600px;margin:0 auto;padding:24px;color:#1f2937">
              <div style="border-bottom:2px solid #1976d2;padding-bottom:12px;margin-bottom:16px">
                <strong style="font-size:18px;color:#1976d2">EthelPMS</strong>
              </div>
              <h2 style="margin:0 0 12px;font-size:18px">{safeTitle}</h2>
              <p style="line-height:1.6;margin:0 0 20px">{safeBody}</p>
              <hr style="border:none;border-top:1px solid #e5e7eb;margin:20px 0"/>
              <p style="font-size:12px;color:#6b7280">This is an automated notification from EthelPMS.</p>
            </div>
            """;
    }

    [GeneratedRegex(@"[^\d+]")]
    private static partial Regex NonDigitPlusRegex();
}
