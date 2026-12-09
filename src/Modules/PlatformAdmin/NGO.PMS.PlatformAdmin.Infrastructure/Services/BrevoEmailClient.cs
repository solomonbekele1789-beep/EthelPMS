using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NGO.PMS.PlatformAdmin.Application.Abstractions;

namespace NGO.PMS.PlatformAdmin.Infrastructure.Services;

public sealed class BrevoEmailClient : IBrevoEmailClient
{
    private readonly HttpClient _http;
    private readonly IConfiguration _config;
    private readonly ILogger<BrevoEmailClient> _logger;

    public BrevoEmailClient(
        HttpClient http,
        IConfiguration config,
        ILogger<BrevoEmailClient> logger)
    {
        _http = http;
        _config = config;
        _logger = logger;
    }

    public async Task<string?> SendActivationKeyEmailAsync(
        string toEmail,
        string adminName,
        string organizationName,
        string activationKey,
        string activationUrl,
        int ttlMinutes,
        CancellationToken ct = default)
    {
        var safeOrg = WebUtility.HtmlEncode(organizationName);
        var safeName = WebUtility.HtmlEncode(adminName);
        var safeKey = WebUtility.HtmlEncode(activationKey);
        var safeUrl = WebUtility.HtmlEncode(activationUrl);

        var html = $"""
            <div style="font-family:Inter,Segoe UI,Arial,sans-serif;max-width:560px;margin:0 auto;color:#0f172a;padding:24px;">
              <h2 style="margin:0 0 12px;color:#1e293b;">Activate your EthelPMS workspace</h2>
              <p style="margin:0 0 16px;line-height:1.6;">Hello {safeName},</p>
              <p style="margin:0 0 16px;line-height:1.6;">
                Use the one-time activation key below to verify and provision your 30-day free trial workspace for <strong>{safeOrg}</strong>:
              </p>
              <div style="background:#f8fafc;border:1px solid #cbd5e1;border-radius:8px;padding:18px;text-align:center;margin:20px 0;">
                <span style="font-family:Consolas,monospace;font-size:24px;font-weight:700;letter-spacing:2px;color:#1d4ed8;">{safeKey}</span>
              </div>
              <p style="text-align:center;margin:20px 0;">
                <a href="{safeUrl}" style="display:inline-block;background:#2563eb;color:#ffffff;text-decoration:none;padding:12px 24px;border-radius:6px;font-weight:600;">
                  Activate Workspace
                </a>
              </p>
              <p style="font-size:13px;color:#475569;line-height:1.5;">
                Expires in {ttlMinutes} minutes · Valid for one-time use for <strong>{safeOrg}</strong> only.
                If you did not request this workspace, you can safely ignore this email.
              </p>
            </div>
            """;

        return await SendEmailAsync(
            toEmail,
            adminName,
            $"Your EthelPMS Activation Key for {organizationName}",
            html,
            ct);
    }

    public async Task SendWorkspaceReadyEmailAsync(
        string toEmail,
        string adminName,
        string organizationName,
        string slug,
        DateTimeOffset trialEndsAt,
        IReadOnlyList<string> enabledModules,
        CancellationToken ct = default)
    {
        var safeOrg = WebUtility.HtmlEncode(organizationName);
        var safeName = WebUtility.HtmlEncode(adminName);
        var safeSlug = WebUtility.HtmlEncode(slug);

        var html = $"""
            <div style="font-family:Inter,Segoe UI,Arial,sans-serif;max-width:560px;margin:0 auto;color:#0f172a;padding:24px;">
              <h2 style="margin:0 0 12px;color:#1e293b;">Welcome to EthelPMS, {safeOrg}</h2>
              <p style="margin:0 0 16px;line-height:1.6;">Hello {safeName},</p>
              <p style="margin:0 0 16px;line-height:1.6;">
                Your workspace (<code>{safeSlug}</code>) is now live with <strong>{enabledModules.Count}</strong> enabled modules.
                Your 30-day free trial runs through <strong>{trialEndsAt:yyyy-MM-dd}</strong>.
              </p>
            </div>
            """;

        await SendEmailAsync(toEmail, adminName, $"Workspace Ready: {organizationName}", html, ct);
    }

    public async Task SendTrialLifecycleEmailAsync(
        string toEmail,
        string organizationName,
        int daysRemaining,
        string lockMode,
        CancellationToken ct = default)
    {
        var safeOrg = WebUtility.HtmlEncode(organizationName);
        var subject = daysRemaining > 0
            ? $"EthelPMS Trial Notice: {daysRemaining} day(s) remaining for {organizationName}"
            : $"EthelPMS Trial Expired for {organizationName}";

        var body = daysRemaining > 0
            ? $"Your EthelPMS trial for <strong>{safeOrg}</strong> ends in <strong>{daysRemaining} day(s)</strong>. Contact our team to convert to a full subscription with zero data loss."
            : $"Your 30-day EthelPMS trial for <strong>{safeOrg}</strong> has ended. Workspace access is currently set to <strong>{WebUtility.HtmlEncode(lockMode)}</strong>. Contact support to activate your subscription.";

        var html = $"""
            <div style="font-family:Inter,Segoe UI,Arial,sans-serif;max-width:560px;margin:0 auto;color:#0f172a;padding:24px;">
              <h2 style="margin:0 0 12px;color:#1e293b;">EthelPMS Trial Update</h2>
              <p style="line-height:1.6;">{body}</p>
            </div>
            """;

        await SendEmailAsync(toEmail, organizationName, subject, html, ct);
    }

    private async Task<string?> SendEmailAsync(
        string toEmail,
        string toName,
        string subject,
        string htmlContent,
        CancellationToken ct)
    {
        var apiKey = _config["BrevoSettings:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey) || apiKey.StartsWith("USE_", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning(
                "BrevoSettings:ApiKey is not configured. Skipping live Brevo HTTP send for '{Subject}' to {Email}.",
                subject, toEmail);
            return "dev-local-noop";
        }

        var baseUrl = _config["BrevoSettings:BaseUrl"]?.TrimEnd('/') ?? "https://api.brevo.com/v3";
        var senderEmail = _config["BrevoSettings:SenderEmail"] ?? "onboarding@ethelpms.com";
        var senderName = _config["BrevoSettings:SenderName"] ?? "EthelPMS Workspace";
        var replyTo = _config["BrevoSettings:ReplyToEmail"];

        var payload = new Dictionary<string, object>
        {
            ["sender"] = new { name = senderName, email = senderEmail },
            ["to"] = new[] { new { email = toEmail, name = toName } },
            ["subject"] = subject,
            ["htmlContent"] = htmlContent
        };
        if (!string.IsNullOrWhiteSpace(replyTo))
            payload["replyTo"] = new { email = replyTo };

        // Bounded 3-attempt exponential retry for transient HTTP failures
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, $"{baseUrl}/smtp/email");
                request.Headers.Add("api-key", apiKey);
                request.Content = JsonContent.Create(payload);

                using var response = await _http.SendAsync(request, ct);
                if (response.IsSuccessStatusCode)
                {
                    var json = await response.Content.ReadAsStringAsync(ct);
                    using var doc = JsonDocument.Parse(json);
                    return doc.RootElement.TryGetProperty("messageId", out var mid)
                        ? mid.GetString()
                        : null;
                }

                var errBody = await response.Content.ReadAsStringAsync(ct);
                _logger.LogWarning(
                    "Brevo API returned {StatusCode} (attempt {Attempt}/3): {Body}",
                    (int)response.StatusCode, attempt, errBody);

                if ((int)response.StatusCode < 500 && response.StatusCode != HttpStatusCode.TooManyRequests)
                    break;
            }
            catch (Exception ex) when (attempt < 3)
            {
                _logger.LogWarning(ex, "Transient error calling Brevo API (attempt {Attempt}/3)", attempt);
            }

            await Task.Delay(TimeSpan.FromMilliseconds(250 * Math.Pow(2, attempt)), ct);
        }

        return null;
    }
}
