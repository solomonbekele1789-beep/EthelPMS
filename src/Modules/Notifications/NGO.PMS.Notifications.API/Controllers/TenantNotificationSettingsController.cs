using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using NGO.PMS.SharedKernel.MultiTenancy;
using Npgsql;

namespace NGO.PMS.Notifications.API.Controllers;

/// <summary>
/// Allows Tenant Organization Admins to choose Email Only / SMS Only / Both within
/// SuperAdmin's ceiling, set quiet hours and language, and view monthly usage (never exposes API keys).
/// </summary>
[ApiController]
[Route("api/v1/notifications/org-settings")]
[Authorize]
public class TenantNotificationSettingsController(
    IConfiguration configuration,
    ITenantContextAccessor tenantAccessor) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        if (!Guid.TryParse(tenantAccessor.CurrentTenant?.Id, out var tenantId))
            return BadRequest(new { message = "Tenant context not resolved." });

        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var policy = await conn.QueryFirstOrDefaultAsync<OrgPolicyRow>(
            """
            SELECT superadmin_allowed_mode AS SuperadminAllowedMode,
                   tenant_selected_mode AS TenantSelectedMode,
                   allow_system_fallback AS AllowSystemFallback,
                   monthly_email_limit AS MonthlyEmailLimit,
                   monthly_sms_limit AS MonthlySmsLimit,
                   to_char(quiet_hours_start, 'HH24:MI') AS QuietHoursStart,
                   to_char(quiet_hours_end, 'HH24:MI') AS QuietHoursEnd,
                   default_language AS DefaultLanguage
            FROM platform.tenant_notification_policies
            WHERE tenant_id = @TenantId
            """,
            new { TenantId = tenantId })
            ?? new OrgPolicyRow("EmailAndSms", "EmailOnly", false, 5000, 500, null, null, "en");

        var providers = (await conn.QueryAsync<ActiveProviderNameRow>(
            """
            SELECT channel AS Channel, provider_name AS ProviderName, last_test_status AS LastTestStatus
            FROM platform.tenant_notification_providers
            WHERE tenant_id = @TenantId AND is_active = true
            """,
            new { TenantId = tenantId })).ToList();

        var usage = await conn.QueryFirstOrDefaultAsync<MonthlyUsageRow>(
            """
            SELECT COUNT(1) FILTER (WHERE channel = 'Email' AND status IN ('Sent', 'Delivered'))::int AS EmailsUsedThisMonth,
                   COUNT(1) FILTER (WHERE channel = 'Sms' AND status IN ('Sent', 'Delivered'))::int AS SmsUsedThisMonth
            FROM collab.notification_delivery_logs
            WHERE tenant_id = @TenantId AND created_at >= date_trunc('month', NOW())
            """,
            new { TenantId = tenantId }) ?? new MonthlyUsageRow(0, 0);

        return Ok(new
        {
            policy.SuperadminAllowedMode,
            policy.TenantSelectedMode,
            policy.AllowSystemFallback,
            policy.MonthlyEmailLimit,
            policy.MonthlySmsLimit,
            policy.QuietHoursStart,
            policy.QuietHoursEnd,
            policy.DefaultLanguage,
            usage.EmailsUsedThisMonth,
            usage.SmsUsedThisMonth,
            emailProvider = providers.FirstOrDefault(p => p.Channel == "Email")?.ProviderName,
            smsProvider = providers.FirstOrDefault(p => p.Channel == "Sms")?.ProviderName
        });
    }

    [HttpPut]
    public async Task<IActionResult> Update([FromBody] UpdateOrgNotificationSettingsRequest request, CancellationToken ct)
    {
        if (!Guid.TryParse(tenantAccessor.CurrentTenant?.Id, out var tenantId))
            return BadRequest(new { message = "Tenant context not resolved." });

        var connStr = configuration.GetConnectionString("DefaultConnection");
        await using var conn = new NpgsqlConnection(connStr);

        var allowed = await conn.ExecuteScalarAsync<string?>(
            "SELECT superadmin_allowed_mode FROM platform.tenant_notification_policies WHERE tenant_id = @TenantId",
            new { TenantId = tenantId }) ?? "EmailAndSms";

        if (!IsSelectionWithinCeiling(allowed, request.TenantSelectedMode))
            return BadRequest(new { message = $"Selected mode '{request.TenantSelectedMode}' exceeds your organization's allowed channel tier ('{allowed}')." });

        TimeSpan? qStart = TimeSpan.TryParse(request.QuietHoursStart, out var s) ? s : null;
        TimeSpan? qEnd = TimeSpan.TryParse(request.QuietHoursEnd, out var e) ? e : null;
        var lang = string.Equals(request.DefaultLanguage, "am", StringComparison.OrdinalIgnoreCase) ? "am" : "en";

        await conn.ExecuteAsync(
            """
            INSERT INTO platform.tenant_notification_policies
                (tenant_id, tenant_selected_mode, quiet_hours_start, quiet_hours_end, default_language, updated_at)
            VALUES
                (@TenantId, @SelectedMode, @QuietStart, @QuietEnd, @Lang, NOW())
            ON CONFLICT (tenant_id) DO UPDATE SET
                tenant_selected_mode = EXCLUDED.tenant_selected_mode,
                quiet_hours_start = EXCLUDED.quiet_hours_start,
                quiet_hours_end = EXCLUDED.quiet_hours_end,
                default_language = EXCLUDED.default_language,
                updated_at = NOW()
            """,
            new
            {
                TenantId = tenantId,
                SelectedMode = request.TenantSelectedMode,
                QuietStart = qStart,
                QuietEnd = qEnd,
                Lang = lang
            });

        return Ok(new { success = true });
    }

    private static bool IsSelectionWithinCeiling(string allowed, string selected)
    {
        if (selected.Equals("InAppOnly", StringComparison.OrdinalIgnoreCase)) return true;
        if (allowed.Equals("EmailAndSms", StringComparison.OrdinalIgnoreCase)) return true;
        if (allowed.Equals("EmailOnly", StringComparison.OrdinalIgnoreCase))
            return selected.Equals("EmailOnly", StringComparison.OrdinalIgnoreCase);
        if (allowed.Equals("SmsOnly", StringComparison.OrdinalIgnoreCase))
            return selected.Equals("SmsOnly", StringComparison.OrdinalIgnoreCase);
        return false;
    }

    private sealed record OrgPolicyRow(string SuperadminAllowedMode, string TenantSelectedMode, bool AllowSystemFallback, int MonthlyEmailLimit, int MonthlySmsLimit, string? QuietHoursStart, string? QuietHoursEnd, string DefaultLanguage);
    private sealed record ActiveProviderNameRow(string Channel, string ProviderName, string? LastTestStatus);
    private sealed record MonthlyUsageRow(int EmailsUsedThisMonth, int SmsUsedThisMonth);
}

public record UpdateOrgNotificationSettingsRequest(
    string TenantSelectedMode,
    string? QuietHoursStart = null,
    string? QuietHoursEnd = null,
    string DefaultLanguage = "en");
