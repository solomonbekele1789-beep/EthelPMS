using System.Text.Json;
using Dapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NGO.PMS.Notifications.Application.Abstractions;
using Npgsql;

namespace NGO.PMS.Notifications.Infrastructure.Services;

/// <summary>
/// Resolves System Default vs Per-Tenant encrypted providers, enforces channel ceilings,
/// tenant selections, monthly quotas, quiet hours, and writes delivery audit logs.
/// </summary>
public sealed class NotificationRoutingEngine(
    IConfiguration configuration,
    ISecretProtector protector,
    IEnumerable<IEmailProviderAdapter> emailAdapters,
    IEnumerable<ISmsProviderAdapter> smsAdapters,
    ILogger<NotificationRoutingEngine> logger) : INotificationDeliveryDispatcher
{
    public async Task<DeliveryOutcome> DispatchAsync(ExternalNotificationRequest request, CancellationToken ct = default)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        if (string.IsNullOrWhiteSpace(connStr))
            return new DeliveryOutcome(false, false, false, false, "No database connection.");

        await using var conn = new NpgsqlConnection(connStr);

        // Resolve recipient email/phone from identity.users if only RecipientUserId was provided
        var targetEmail = request.RecipientEmail;
        var targetPhone = request.RecipientPhone;
        string? targetName = null;

        if (request.RecipientUserId.HasValue && (string.IsNullOrWhiteSpace(targetEmail) || string.IsNullOrWhiteSpace(targetPhone)))
        {
            var userRow = await conn.QueryFirstOrDefaultAsync<UserContactRow>(
                "SELECT email AS Email, first_name AS FirstName, last_name AS LastName FROM identity.users WHERE id = @Id AND is_deleted = false",
                new { Id = request.RecipientUserId.Value });
            if (userRow is not null)
            {
                targetEmail ??= userRow.Email;
                targetName = $"{userRow.FirstName} {userRow.LastName}".Trim();
            }
        }

        // Load tenant policy & user preference for tenant-scoped events
        TenantPolicyRow? policy = null;
        if (!request.IsSystemLevel && request.TenantId.HasValue)
        {
            policy = await conn.QueryFirstOrDefaultAsync<TenantPolicyRow>(
                """
                SELECT superadmin_allowed_mode AS SuperadminAllowedMode,
                       tenant_selected_mode AS TenantSelectedMode,
                       allow_system_fallback AS AllowSystemFallback,
                       monthly_email_limit AS MonthlyEmailLimit,
                       monthly_sms_limit AS MonthlySmsLimit,
                       quiet_hours_start AS QuietHoursStart,
                       quiet_hours_end AS QuietHoursEnd
                FROM platform.tenant_notification_policies
                WHERE tenant_id = @TenantId
                """,
                new { TenantId = request.TenantId.Value });
        }

        var canEmail = request.SendEmail && !string.IsNullOrWhiteSpace(targetEmail);
        var canSms = request.SendSms && !string.IsNullOrWhiteSpace(targetPhone);

        if (!request.IsSystemLevel && policy is not null)
        {
            canEmail = canEmail
                && ModeAllowsEmail(policy.SuperadminAllowedMode)
                && ModeAllowsEmail(policy.TenantSelectedMode);

            canSms = canSms
                && ModeAllowsSms(policy.SuperadminAllowedMode)
                && ModeAllowsSms(policy.TenantSelectedMode);

            // Quiet hours: defer/skip non-urgent SMS
            if (canSms && !request.IsUrgent && !request.IsMandatory && IsWithinQuietHours(policy.QuietHoursStart, policy.QuietHoursEnd))
            {
                await LogDeliveryAsync(conn, request, "Sms", "policy", false, PhoneAndTextUtilities.MaskPhone(targetPhone!), "Skipped", null, 0, "QUIET_HOURS", "Non-urgent SMS suppressed during tenant quiet hours.");
                canSms = false;
            }
        }

        // Intersect user preferences (unless mandatory security/safeguarding event)
        if (!request.IsSystemLevel && !request.IsMandatory && request.RecipientUserId.HasValue)
        {
            var pref = await conn.QueryFirstOrDefaultAsync<UserPrefRow>(
                """
                SELECT email_enabled AS EmailEnabled, sms_enabled AS SmsEnabled
                FROM collab.user_notification_preferences
                WHERE user_id = @UserId AND event_type = @EventType AND is_deleted = false
                LIMIT 1
                """,
                new { UserId = request.RecipientUserId.Value, request.EventType });

            if (pref is not null)
            {
                if (!pref.EmailEnabled) canEmail = false;
                if (!pref.SmsEnabled) canSms = false;
            }
        }

        bool emailAttempted = false, emailSent = false;
        bool smsAttempted = false, smsSent = false;

        // ── EMAIL DISPATCH ──
        if (canEmail)
        {
            if (policy is not null && await HasExceededMonthlyQuotaAsync(conn, request.TenantId, "Email", policy.MonthlyEmailLimit))
            {
                await LogDeliveryAsync(conn, request, "Email", "quota", false, PhoneAndTextUtilities.MaskEmail(targetEmail!), "Skipped", null, 0, "QUOTA_EXCEEDED", "Monthly tenant email quota reached.");
            }
            else
            {
                var (creds, usedSystem) = await ResolveCredentialsAsync(conn, request.TenantId, "Email", request.IsSystemLevel, policy?.AllowSystemFallback ?? false);
                if (creds is null)
                {
                    await LogDeliveryAsync(conn, request, "Email", "none", false, PhoneAndTextUtilities.MaskEmail(targetEmail!), "Skipped", null, 0, "SKIPPED_NO_PROVIDER", "No active email provider configured.");
                }
                else
                {
                    emailAttempted = true;
                    var msg = new EmailDispatchMessage(
                        targetEmail!,
                        targetName,
                        request.Title,
                        PhoneAndTextUtilities.BuildSimpleEmailHtml(request.Title, request.Body),
                        request.Body);

                    var result = await SendDirectEmailInternalAsync(creds, msg, ct);
                    emailSent = result.Success;
                    await LogDeliveryAsync(conn, request, "Email", creds.ProviderName, usedSystem,
                        PhoneAndTextUtilities.MaskEmail(targetEmail!),
                        result.Success ? "Sent" : "Failed",
                        result.ProviderMessageId, 0, result.ErrorCode, result.ErrorMessage);
                }
            }
        }

        // ── SMS DISPATCH ──
        if (canSms)
        {
            var e164 = PhoneAndTextUtilities.NormalizeToE164(targetPhone);
            if (e164 is null)
            {
                await LogDeliveryAsync(conn, request, "Sms", "validator", false, PhoneAndTextUtilities.MaskPhone(targetPhone!), "Skipped", null, 0, "INVALID_PHONE", "Phone number could not be normalized to E.164.");
            }
            else if (policy is not null && await HasExceededMonthlyQuotaAsync(conn, request.TenantId, "Sms", policy.MonthlySmsLimit))
            {
                await LogDeliveryAsync(conn, request, "Sms", "quota", false, PhoneAndTextUtilities.MaskPhone(e164), "Skipped", null, 0, "QUOTA_EXCEEDED", "Monthly tenant SMS quota reached.");
            }
            else
            {
                var (creds, usedSystem) = await ResolveCredentialsAsync(conn, request.TenantId, "Sms", request.IsSystemLevel, policy?.AllowSystemFallback ?? false);
                if (creds is null)
                {
                    await LogDeliveryAsync(conn, request, "Sms", "none", false, PhoneAndTextUtilities.MaskPhone(e164), "Skipped", null, 0, "SKIPPED_NO_PROVIDER", "No active SMS provider configured.");
                }
                else
                {
                    smsAttempted = true;
                    var smsBody = $"{request.Title}: {request.Body}";
                    var result = await SendDirectSmsInternalAsync(creds, new SmsDispatchMessage(e164, smsBody), ct);
                    smsSent = result.Success;
                    await LogDeliveryAsync(conn, request, "Sms", creds.ProviderName, usedSystem,
                        PhoneAndTextUtilities.MaskPhone(e164),
                        result.Success ? "Sent" : "Failed",
                        result.ProviderMessageId, result.SmsSegments, result.ErrorCode, result.ErrorMessage);
                }
            }
        }

        return new DeliveryOutcome(emailAttempted, emailSent, smsAttempted, smsSent);
    }

    public Task<ProviderSendResult> SendDirectEmailTestAsync(ProviderCredentials credentials, string toEmail, CancellationToken ct = default)
    {
        var msg = new EmailDispatchMessage(
            toEmail,
            "SuperAdmin Test",
            "EthelPMS Notification Provider Test",
            PhoneAndTextUtilities.BuildSimpleEmailHtml("Provider Connection Verified", $"Your {credentials.ProviderName} email provider is configured and delivering properly."),
            $"Your {credentials.ProviderName} email provider is configured and delivering properly.");
        return SendDirectEmailInternalAsync(credentials, msg, ct);
    }

    public Task<ProviderSendResult> SendDirectSmsTestAsync(ProviderCredentials credentials, string toPhone, CancellationToken ct = default)
    {
        var e164 = PhoneAndTextUtilities.NormalizeToE164(toPhone);
        if (e164 is null)
            return Task.FromResult(new ProviderSendResult(false, ErrorCode: "INVALID_PHONE", ErrorMessage: "Invalid phone number format. Use +2519... or 09..."));

        return SendDirectSmsInternalAsync(credentials, new SmsDispatchMessage(e164, $"EthelPMS Test: {credentials.ProviderName} SMS gateway is active."), ct);
    }

    private async Task<ProviderSendResult> SendDirectEmailInternalAsync(ProviderCredentials creds, EmailDispatchMessage msg, CancellationToken ct)
    {
        var adapter = emailAdapters.FirstOrDefault(a => a.ProviderKey.Equals(creds.ProviderName, StringComparison.OrdinalIgnoreCase));
        if (adapter is null)
            return new ProviderSendResult(false, ErrorCode: "UNSUPPORTED_PROVIDER", ErrorMessage: $"Unsupported email provider '{creds.ProviderName}'.");
        return await adapter.SendAsync(creds, msg, ct);
    }

    private async Task<ProviderSendResult> SendDirectSmsInternalAsync(ProviderCredentials creds, SmsDispatchMessage msg, CancellationToken ct)
    {
        var adapter = smsAdapters.FirstOrDefault(a => a.ProviderKey.Equals(creds.ProviderName, StringComparison.OrdinalIgnoreCase));
        if (adapter is null)
            return new ProviderSendResult(false, ErrorCode: "UNSUPPORTED_PROVIDER", ErrorMessage: $"Unsupported SMS provider '{creds.ProviderName}'.");
        return await adapter.SendAsync(creds, msg, ct);
    }

    private async Task<(ProviderCredentials? Creds, bool UsedSystemDefault)> ResolveCredentialsAsync(
        NpgsqlConnection conn, Guid? tenantId, string channel, bool isSystemLevel, bool allowSystemFallback)
    {
        if (!isSystemLevel && tenantId.HasValue)
        {
            var tenantRow = await conn.QueryFirstOrDefaultAsync<ProviderDbRow>(
                """
                SELECT provider_name AS ProviderName, api_key_encrypted AS ApiKeyEncrypted,
                       extra_config_enc AS ExtraConfigEnc, sender_identity AS SenderIdentity,
                       sender_display_name AS SenderDisplayName
                FROM platform.tenant_notification_providers
                WHERE tenant_id = @TenantId AND channel = @Channel AND is_active = true
                LIMIT 1
                """,
                new { TenantId = tenantId.Value, Channel = channel });

            if (tenantRow is not null)
                return (DecryptRow(tenantRow), false);

            if (!allowSystemFallback)
                return (null, false);
        }

        var sysRow = await conn.QueryFirstOrDefaultAsync<ProviderDbRow>(
            """
            SELECT provider_name AS ProviderName, api_key_encrypted AS ApiKeyEncrypted,
                   extra_config_enc AS ExtraConfigEnc, sender_identity AS SenderIdentity,
                   sender_display_name AS SenderDisplayName
            FROM platform.system_notification_providers
            WHERE channel = @Channel AND is_active = true
            LIMIT 1
            """,
            new { Channel = channel });

        return sysRow is not null ? (DecryptRow(sysRow), true) : (null, false);
    }

    private ProviderCredentials DecryptRow(ProviderDbRow row)
    {
        var apiKey = protector.Decrypt(row.ApiKeyEncrypted);
        var extra = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(row.ExtraConfigEnc))
        {
            try
            {
                var json = protector.Decrypt(row.ExtraConfigEnc);
                var parsed = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
                if (parsed is not null)
                    extra = new Dictionary<string, string>(parsed, StringComparer.OrdinalIgnoreCase);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to decrypt extra_config_enc for provider {Provider}", row.ProviderName);
            }
        }
        return new ProviderCredentials(row.ProviderName, apiKey, row.SenderIdentity, row.SenderDisplayName, extra);
    }

    private static async Task<bool> HasExceededMonthlyQuotaAsync(NpgsqlConnection conn, Guid? tenantId, string channel, int limit)
    {
        if (!tenantId.HasValue || limit <= 0) return false;
        var count = await conn.ExecuteScalarAsync<int>(
            """
            SELECT COUNT(1)::int
            FROM collab.notification_delivery_logs
            WHERE tenant_id = @TenantId
              AND channel = @Channel
              AND status IN ('Sent', 'Delivered')
              AND created_at >= date_trunc('month', NOW())
            """,
            new { TenantId = tenantId.Value, Channel = channel });
        return count >= limit;
    }

    private static async Task LogDeliveryAsync(
        NpgsqlConnection conn, ExternalNotificationRequest req, string channel, string providerName,
        bool usedSystemDefault, string maskedRecipient, string status, string? providerMessageId,
        int smsSegments, string? errorCode, string? errorMessage)
    {
        try
        {
            await conn.ExecuteAsync(
                """
                INSERT INTO collab.notification_delivery_logs
                    (notification_id, tenant_id, channel, provider_name, used_system_default,
                     recipient_masked, event_type, status, provider_message_id, sms_segments, error_code, error_message)
                VALUES
                    (@NotificationId, @TenantId, @Channel, @ProviderName, @UsedSystemDefault,
                     @RecipientMasked, @EventType, @Status, @ProviderMessageId, @SmsSegments, @ErrorCode, @ErrorMessage)
                """,
                new
                {
                    req.NotificationId,
                    req.TenantId,
                    Channel = channel,
                    ProviderName = providerName,
                    UsedSystemDefault = usedSystemDefault,
                    RecipientMasked = maskedRecipient,
                    req.EventType,
                    Status = status,
                    ProviderMessageId = providerMessageId,
                    SmsSegments = smsSegments,
                    ErrorCode = errorCode,
                    ErrorMessage = errorMessage
                });
        }
        catch
        {
            // Never crash business operations on delivery logging
        }
    }

    private static bool ModeAllowsEmail(string mode) =>
        mode.Equals("EmailOnly", StringComparison.OrdinalIgnoreCase)
        || mode.Equals("EmailAndSms", StringComparison.OrdinalIgnoreCase)
        || mode.Equals("Both", StringComparison.OrdinalIgnoreCase);

    private static bool ModeAllowsSms(string mode) =>
        mode.Equals("SmsOnly", StringComparison.OrdinalIgnoreCase)
        || mode.Equals("EmailAndSms", StringComparison.OrdinalIgnoreCase)
        || mode.Equals("Both", StringComparison.OrdinalIgnoreCase);

    private static bool IsWithinQuietHours(TimeSpan? start, TimeSpan? end)
    {
        if (!start.HasValue || !end.HasValue) return false;
        // East Africa Time (UTC+3) default reference
        var eatNow = DateTimeOffset.UtcNow.ToOffset(TimeSpan.FromHours(3)).TimeOfDay;
        if (start.Value < end.Value)
            return eatNow >= start.Value && eatNow < end.Value;
        return eatNow >= start.Value || eatNow < end.Value;
    }

    private sealed record UserContactRow(string Email, string FirstName, string LastName);
    private sealed record UserPrefRow(bool EmailEnabled, bool SmsEnabled);
    private sealed record TenantPolicyRow(
        string SuperadminAllowedMode, string TenantSelectedMode, bool AllowSystemFallback,
        int MonthlyEmailLimit, int MonthlySmsLimit, TimeSpan? QuietHoursStart, TimeSpan? QuietHoursEnd);
    private sealed record ProviderDbRow(
        string ProviderName, string ApiKeyEncrypted, string? ExtraConfigEnc,
        string SenderIdentity, string? SenderDisplayName);
}
