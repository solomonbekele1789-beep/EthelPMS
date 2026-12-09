using System.Security.Claims;
using System.Text.Json;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using NGO.PMS.Notifications.Application.Abstractions;
using Npgsql;

namespace NGO.PMS.Notifications.API.Controllers;

/// <summary>
/// SuperAdmin management of System Default and Per-Tenant encrypted Email/SMS providers,
/// channel ceilings, quotas, live connection testing, and delivery logs.
/// </summary>
[ApiController]
[Route("api/v1/platform/notification-providers")]
[Authorize(Policy = "SuperAdmin")]
public class NotificationProvidersController(
    IConfiguration configuration,
    ISecretProtector protector,
    INotificationDeliveryDispatcher dispatcher) : ControllerBase
{
    // ── System Default Providers ────────────────────────────────
    [HttpGet("system")]
    public async Task<IActionResult> ListSystemProviders(CancellationToken ct)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var rows = await conn.QueryAsync<ProviderSummaryRow>(
            """
            SELECT id AS Id, channel AS Channel, provider_name AS ProviderName,
                   api_key_last4 AS ApiKeyLast4, sender_identity AS SenderIdentity,
                   sender_display_name AS SenderDisplayName, is_active AS IsActive,
                   last_tested_at AS LastTestedAt, last_test_status AS LastTestStatus,
                   last_error_message AS LastErrorMessage, updated_at AS UpdatedAt
            FROM platform.system_notification_providers
            WHERE is_active = true
            ORDER BY channel
            """);

        return Ok(rows.Select(r => new
        {
            r.Id, r.Channel, r.ProviderName,
            maskedKey = $"••••{r.ApiKeyLast4}",
            r.SenderIdentity, r.SenderDisplayName, r.IsActive,
            r.LastTestedAt, r.LastTestStatus, r.LastErrorMessage, r.UpdatedAt
        }));
    }

    [HttpPut("system/{channel}")]
    public async Task<IActionResult> UpsertSystemProvider(
        string channel, [FromBody] UpsertProviderRequest request, CancellationToken ct)
    {
        var normalizedChannel = NormalizeChannel(channel);
        if (normalizedChannel is null)
            return BadRequest(new { message = "Channel must be 'Email' or 'Sms'." });

        if (string.IsNullOrWhiteSpace(request.ProviderName) || string.IsNullOrWhiteSpace(request.SenderIdentity))
            return BadRequest(new { message = "ProviderName and SenderIdentity are required." });

        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var existing = await conn.QueryFirstOrDefaultAsync<ExistingKeyRow>(
            "SELECT id AS Id, api_key_encrypted AS ApiKeyEncrypted, api_key_last4 AS ApiKeyLast4, extra_config_enc AS ExtraConfigEnc FROM platform.system_notification_providers WHERE channel = @Channel AND is_active = true LIMIT 1",
            new { Channel = normalizedChannel });

        var encKey = !string.IsNullOrWhiteSpace(request.ApiKey)
            ? protector.Encrypt(request.ApiKey.Trim())
            : existing?.ApiKeyEncrypted;

        if (string.IsNullOrWhiteSpace(encKey))
            return BadRequest(new { message = "ApiKey is required when creating a provider." });

        var last4 = !string.IsNullOrWhiteSpace(request.ApiKey)
            ? protector.GetLast4(request.ApiKey)
            : existing!.ApiKeyLast4;

        var encExtra = request.ExtraConfig is not null
            ? protector.Encrypt(JsonSerializer.Serialize(request.ExtraConfig))
            : existing?.ExtraConfigEnc;

        var updatedBy = User.FindFirstValue("email") ?? "superadmin";

        if (existing is not null)
        {
            await conn.ExecuteAsync(
                """
                UPDATE platform.system_notification_providers
                SET provider_name = @ProviderName,
                    api_key_encrypted = @ApiKeyEncrypted,
                    api_key_last4 = @ApiKeyLast4,
                    extra_config_enc = @ExtraConfigEnc,
                    sender_identity = @SenderIdentity,
                    sender_display_name = @SenderDisplayName,
                    updated_at = NOW(),
                    updated_by = @UpdatedBy
                WHERE id = @Id
                """,
                new
                {
                    existing.Id,
                    ProviderName = request.ProviderName.Trim().ToLowerInvariant(),
                    ApiKeyEncrypted = encKey,
                    ApiKeyLast4 = last4,
                    ExtraConfigEnc = encExtra,
                    SenderIdentity = request.SenderIdentity.Trim(),
                    SenderDisplayName = request.SenderDisplayName?.Trim(),
                    UpdatedBy = updatedBy
                });
        }
        else
        {
            await conn.ExecuteAsync(
                """
                INSERT INTO platform.system_notification_providers
                    (channel, provider_name, api_key_encrypted, api_key_last4, extra_config_enc,
                     sender_identity, sender_display_name, is_active, updated_by)
                VALUES
                    (@Channel, @ProviderName, @ApiKeyEncrypted, @ApiKeyLast4, @ExtraConfigEnc,
                     @SenderIdentity, @SenderDisplayName, true, @UpdatedBy)
                """,
                new
                {
                    Channel = normalizedChannel,
                    ProviderName = request.ProviderName.Trim().ToLowerInvariant(),
                    ApiKeyEncrypted = encKey,
                    ApiKeyLast4 = last4,
                    ExtraConfigEnc = encExtra,
                    SenderIdentity = request.SenderIdentity.Trim(),
                    SenderDisplayName = request.SenderDisplayName?.Trim(),
                    UpdatedBy = updatedBy
                });
        }

        return Ok(new { success = true, channel = normalizedChannel, maskedKey = $"••••{last4}" });
    }

    [HttpPost("system/{channel}/test")]
    public async Task<IActionResult> TestSystemProvider(
        string channel, [FromBody] TestProviderRequest request, CancellationToken ct)
    {
        var normalizedChannel = NormalizeChannel(channel);
        if (normalizedChannel is null || string.IsNullOrWhiteSpace(request.Recipient))
            return BadRequest(new { message = "Valid channel ('Email' or 'Sms') and recipient are required." });

        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var row = await conn.QueryFirstOrDefaultAsync<ProviderSecretRow>(
            """
            SELECT id AS Id, provider_name AS ProviderName, api_key_encrypted AS ApiKeyEncrypted,
                   extra_config_enc AS ExtraConfigEnc, sender_identity AS SenderIdentity,
                   sender_display_name AS SenderDisplayName
            FROM platform.system_notification_providers
            WHERE channel = @Channel AND is_active = true LIMIT 1
            """,
            new { Channel = normalizedChannel });

        if (row is null)
            return NotFound(new { message = $"No active System Default {normalizedChannel} provider configured." });

        var creds = BuildCredentials(row);
        var result = normalizedChannel == "Email"
            ? await dispatcher.SendDirectEmailTestAsync(creds, request.Recipient.Trim(), ct)
            : await dispatcher.SendDirectSmsTestAsync(creds, request.Recipient.Trim(), ct);

        await conn.ExecuteAsync(
            """
            UPDATE platform.system_notification_providers
            SET last_tested_at = NOW(),
                last_test_status = @Status,
                last_error_message = @Error
            WHERE id = @Id
            """,
            new { row.Id, Status = result.Success ? "Passed" : "Failed", Error = result.ErrorMessage });

        return Ok(result);
    }

    // ── Per-Tenant Providers, Policy & Delivery Logs ────────────
    [HttpGet("tenants/{tenantId:guid}")]
    public async Task<IActionResult> GetTenantNotificationSetup(Guid tenantId, CancellationToken ct)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var providers = (await conn.QueryAsync<ProviderSummaryRow>(
            """
            SELECT id AS Id, channel AS Channel, provider_name AS ProviderName,
                   api_key_last4 AS ApiKeyLast4, sender_identity AS SenderIdentity,
                   sender_display_name AS SenderDisplayName, is_active AS IsActive,
                   last_tested_at AS LastTestedAt, last_test_status AS LastTestStatus,
                   last_error_message AS LastErrorMessage, updated_at AS UpdatedAt
            FROM platform.tenant_notification_providers
            WHERE tenant_id = @TenantId AND is_active = true
            ORDER BY channel
            """,
            new { TenantId = tenantId })).Select(r => new
        {
            r.Id, r.Channel, r.ProviderName,
            maskedKey = $"••••{r.ApiKeyLast4}",
            r.SenderIdentity, r.SenderDisplayName, r.IsActive,
            r.LastTestedAt, r.LastTestStatus, r.LastErrorMessage, r.UpdatedAt
        }).ToList();

        var policy = await conn.QueryFirstOrDefaultAsync<TenantPolicyDto>(
            """
            SELECT superadmin_allowed_mode AS SuperadminAllowedMode,
                   tenant_selected_mode AS TenantSelectedMode,
                   allow_system_fallback AS AllowSystemFallback,
                   monthly_email_limit AS MonthlyEmailLimit,
                   monthly_sms_limit AS MonthlySmsLimit,
                   quiet_hours_start::text AS QuietHoursStart,
                   quiet_hours_end::text AS QuietHoursEnd,
                   default_language AS DefaultLanguage
            FROM platform.tenant_notification_policies
            WHERE tenant_id = @TenantId
            """,
            new { TenantId = tenantId })
            ?? new TenantPolicyDto("EmailAndSms", "EmailOnly", false, 5000, 500, null, null, "en");

        var stats = await conn.QueryFirstOrDefaultAsync<DeliveryStatsRow>(
            """
            SELECT COUNT(1) FILTER (WHERE channel = 'Email' AND status IN ('Sent', 'Delivered'))::int AS EmailsSent30d,
                   COUNT(1) FILTER (WHERE channel = 'Sms' AND status IN ('Sent', 'Delivered'))::int AS SmsSent30d,
                   COALESCE(SUM(sms_segments) FILTER (WHERE channel = 'Sms' AND status IN ('Sent', 'Delivered')), 0)::int AS SmsSegments30d,
                   COUNT(1) FILTER (WHERE status = 'Failed')::int AS Failed30d
            FROM collab.notification_delivery_logs
            WHERE tenant_id = @TenantId AND created_at >= NOW() - INTERVAL '30 days'
            """,
            new { TenantId = tenantId }) ?? new DeliveryStatsRow(0, 0, 0, 0);

        var recentLogs = await conn.QueryAsync<DeliveryLogRow>(
            """
            SELECT id AS Id, channel AS Channel, provider_name AS ProviderName,
                   used_system_default AS UsedSystemDefault, recipient_masked AS RecipientMasked,
                   event_type AS EventType, status AS Status, provider_message_id AS ProviderMessageId,
                   sms_segments AS SmsSegments, error_code AS ErrorCode, error_message AS ErrorMessage,
                   created_at AS CreatedAt
            FROM collab.notification_delivery_logs
            WHERE tenant_id = @TenantId
            ORDER BY created_at DESC
            LIMIT 30
            """,
            new { TenantId = tenantId });

        return Ok(new { providers, policy, stats, recentLogs });
    }

    [HttpPut("tenants/{tenantId:guid}/providers/{channel}")]
    public async Task<IActionResult> UpsertTenantProvider(
        Guid tenantId, string channel, [FromBody] UpsertProviderRequest request, CancellationToken ct)
    {
        var normalizedChannel = NormalizeChannel(channel);
        if (normalizedChannel is null)
            return BadRequest(new { message = "Channel must be 'Email' or 'Sms'." });

        if (string.IsNullOrWhiteSpace(request.ProviderName) || string.IsNullOrWhiteSpace(request.SenderIdentity))
            return BadRequest(new { message = "ProviderName and SenderIdentity are required." });

        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var existing = await conn.QueryFirstOrDefaultAsync<ExistingKeyRow>(
            "SELECT id AS Id, api_key_encrypted AS ApiKeyEncrypted, api_key_last4 AS ApiKeyLast4, extra_config_enc AS ExtraConfigEnc FROM platform.tenant_notification_providers WHERE tenant_id = @TenantId AND channel = @Channel AND is_active = true LIMIT 1",
            new { TenantId = tenantId, Channel = normalizedChannel });

        var encKey = !string.IsNullOrWhiteSpace(request.ApiKey)
            ? protector.Encrypt(request.ApiKey.Trim())
            : existing?.ApiKeyEncrypted;

        if (string.IsNullOrWhiteSpace(encKey))
            return BadRequest(new { message = "ApiKey is required when configuring a new provider." });

        var last4 = !string.IsNullOrWhiteSpace(request.ApiKey)
            ? protector.GetLast4(request.ApiKey)
            : existing!.ApiKeyLast4;

        var encExtra = request.ExtraConfig is not null
            ? protector.Encrypt(JsonSerializer.Serialize(request.ExtraConfig))
            : existing?.ExtraConfigEnc;

        if (existing is not null)
        {
            await conn.ExecuteAsync(
                """
                UPDATE platform.tenant_notification_providers
                SET provider_name = @ProviderName,
                    api_key_encrypted = @ApiKeyEncrypted,
                    api_key_last4 = @ApiKeyLast4,
                    extra_config_enc = @ExtraConfigEnc,
                    sender_identity = @SenderIdentity,
                    sender_display_name = @SenderDisplayName,
                    updated_at = NOW()
                WHERE id = @Id
                """,
                new
                {
                    existing.Id,
                    ProviderName = request.ProviderName.Trim().ToLowerInvariant(),
                    ApiKeyEncrypted = encKey,
                    ApiKeyLast4 = last4,
                    ExtraConfigEnc = encExtra,
                    SenderIdentity = request.SenderIdentity.Trim(),
                    SenderDisplayName = request.SenderDisplayName?.Trim()
                });
        }
        else
        {
            await conn.ExecuteAsync(
                """
                INSERT INTO platform.tenant_notification_providers
                    (tenant_id, channel, provider_name, api_key_encrypted, api_key_last4,
                     extra_config_enc, sender_identity, sender_display_name, is_active)
                VALUES
                    (@TenantId, @Channel, @ProviderName, @ApiKeyEncrypted, @ApiKeyLast4,
                     @ExtraConfigEnc, @SenderIdentity, @SenderDisplayName, true)
                """,
                new
                {
                    TenantId = tenantId,
                    Channel = normalizedChannel,
                    ProviderName = request.ProviderName.Trim().ToLowerInvariant(),
                    ApiKeyEncrypted = encKey,
                    ApiKeyLast4 = last4,
                    ExtraConfigEnc = encExtra,
                    SenderIdentity = request.SenderIdentity.Trim(),
                    SenderDisplayName = request.SenderDisplayName?.Trim()
                });
        }

        return Ok(new { success = true, channel = normalizedChannel, maskedKey = $"••••{last4}" });
    }

    [HttpPost("tenants/{tenantId:guid}/providers/{channel}/test")]
    public async Task<IActionResult> TestTenantProvider(
        Guid tenantId, string channel, [FromBody] TestProviderRequest request, CancellationToken ct)
    {
        var normalizedChannel = NormalizeChannel(channel);
        if (normalizedChannel is null || string.IsNullOrWhiteSpace(request.Recipient))
            return BadRequest(new { message = "Valid channel ('Email' or 'Sms') and recipient are required." });

        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var row = await conn.QueryFirstOrDefaultAsync<ProviderSecretRow>(
            """
            SELECT id AS Id, provider_name AS ProviderName, api_key_encrypted AS ApiKeyEncrypted,
                   extra_config_enc AS ExtraConfigEnc, sender_identity AS SenderIdentity,
                   sender_display_name AS SenderDisplayName
            FROM platform.tenant_notification_providers
            WHERE tenant_id = @TenantId AND channel = @Channel AND is_active = true LIMIT 1
            """,
            new { TenantId = tenantId, Channel = normalizedChannel });

        if (row is null)
            return NotFound(new { message = $"No active {normalizedChannel} provider configured for this tenant." });

        var creds = BuildCredentials(row);
        var result = normalizedChannel == "Email"
            ? await dispatcher.SendDirectEmailTestAsync(creds, request.Recipient.Trim(), ct)
            : await dispatcher.SendDirectSmsTestAsync(creds, request.Recipient.Trim(), ct);

        await conn.ExecuteAsync(
            """
            UPDATE platform.tenant_notification_providers
            SET last_tested_at = NOW(),
                last_test_status = @Status,
                last_error_message = @Error
            WHERE id = @Id
            """,
            new { row.Id, Status = result.Success ? "Passed" : "Failed", Error = result.ErrorMessage });

        return Ok(result);
    }

    [HttpPut("tenants/{tenantId:guid}/policy")]
    public async Task<IActionResult> UpdateTenantPolicy(
        Guid tenantId, [FromBody] UpdateSuperAdminTenantPolicyRequest request, CancellationToken ct)
    {
        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        await conn.ExecuteAsync(
            """
            INSERT INTO platform.tenant_notification_policies
                (tenant_id, superadmin_allowed_mode, allow_system_fallback, monthly_email_limit, monthly_sms_limit, updated_at)
            VALUES
                (@TenantId, @AllowedMode, @AllowFallback, @EmailLimit, @SmsLimit, NOW())
            ON CONFLICT (tenant_id) DO UPDATE SET
                superadmin_allowed_mode = EXCLUDED.superadmin_allowed_mode,
                allow_system_fallback = EXCLUDED.allow_system_fallback,
                monthly_email_limit = EXCLUDED.monthly_email_limit,
                monthly_sms_limit = EXCLUDED.monthly_sms_limit,
                updated_at = NOW()
            """,
            new
            {
                TenantId = tenantId,
                AllowedMode = request.SuperadminAllowedMode,
                AllowFallback = request.AllowSystemFallback,
                EmailLimit = Math.Max(0, request.MonthlyEmailLimit),
                SmsLimit = Math.Max(0, request.MonthlySmsLimit)
            });

        return Ok(new { success = true });
    }

    private ProviderCredentials BuildCredentials(ProviderSecretRow row)
    {
        var extra = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (!string.IsNullOrWhiteSpace(row.ExtraConfigEnc))
        {
            var json = protector.Decrypt(row.ExtraConfigEnc);
            var parsed = JsonSerializer.Deserialize<Dictionary<string, string>>(json);
            if (parsed is not null) extra = new Dictionary<string, string>(parsed, StringComparer.OrdinalIgnoreCase);
        }
        return new ProviderCredentials(row.ProviderName, protector.Decrypt(row.ApiKeyEncrypted), row.SenderIdentity, row.SenderDisplayName, extra);
    }

    private static string? NormalizeChannel(string channel) =>
        channel.Equals("Email", StringComparison.OrdinalIgnoreCase) ? "Email"
        : channel.Equals("Sms", StringComparison.OrdinalIgnoreCase) ? "Sms"
        : null;

    private sealed record ExistingKeyRow(Guid Id, string ApiKeyEncrypted, string ApiKeyLast4, string? ExtraConfigEnc);
    private sealed record ProviderSecretRow(Guid Id, string ProviderName, string ApiKeyEncrypted, string? ExtraConfigEnc, string SenderIdentity, string? SenderDisplayName);
    private sealed record ProviderSummaryRow(Guid Id, string Channel, string ProviderName, string ApiKeyLast4, string SenderIdentity, string? SenderDisplayName, bool IsActive, DateTimeOffset? LastTestedAt, string? LastTestStatus, string? LastErrorMessage, DateTimeOffset UpdatedAt);
    private sealed record TenantPolicyDto(string SuperadminAllowedMode, string TenantSelectedMode, bool AllowSystemFallback, int MonthlyEmailLimit, int MonthlySmsLimit, string? QuietHoursStart, string? QuietHoursEnd, string DefaultLanguage);
    private sealed record DeliveryStatsRow(int EmailsSent30d, int SmsSent30d, int SmsSegments30d, int Failed30d);
    private sealed record DeliveryLogRow(Guid Id, string Channel, string ProviderName, bool UsedSystemDefault, string RecipientMasked, string EventType, string Status, string? ProviderMessageId, int SmsSegments, string? ErrorCode, string? ErrorMessage, DateTimeOffset CreatedAt);
}

public record UpsertProviderRequest(
    string ProviderName,
    string? ApiKey,
    string SenderIdentity,
    string? SenderDisplayName = null,
    Dictionary<string, string>? ExtraConfig = null);

public record TestProviderRequest(string Recipient);

public record UpdateSuperAdminTenantPolicyRequest(
    string SuperadminAllowedMode,
    bool AllowSystemFallback,
    int MonthlyEmailLimit,
    int MonthlySmsLimit);
