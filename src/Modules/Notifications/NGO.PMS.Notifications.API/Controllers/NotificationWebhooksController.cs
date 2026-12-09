using System.Text.Json;
using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace NGO.PMS.Notifications.API.Controllers;

/// <summary>
/// Receives delivery and bounce status callbacks from Brevo, Resend, and AfroMessage.
/// </summary>
[ApiController]
[Route("api/v1/webhooks/notifications")]
[AllowAnonymous]
public class NotificationWebhooksController(IConfiguration configuration) : ControllerBase
{
    [HttpPost("{provider}")]
    public async Task<IActionResult> Receive(string provider, [FromBody] JsonElement payload, CancellationToken ct)
    {
        string? messageId = null;
        string? status = null;

        if (provider.Equals("brevo", StringComparison.OrdinalIgnoreCase))
        {
            if (payload.TryGetProperty("message-id", out var mid)) messageId = mid.GetString();
            if (payload.TryGetProperty("event", out var ev))
            {
                var evStr = ev.GetString()?.ToLowerInvariant();
                status = evStr is "delivered" ? "Delivered"
                    : evStr is "hard_bounce" or "soft_bounce" or "blocked" or "invalid_email" ? "Bounced"
                    : null;
            }
        }
        else if (provider.Equals("resend", StringComparison.OrdinalIgnoreCase))
        {
            if (payload.TryGetProperty("type", out var t))
            {
                var evStr = t.GetString()?.ToLowerInvariant();
                status = evStr == "email.delivered" ? "Delivered"
                    : evStr is "email.bounced" or "email.complained" ? "Bounced"
                    : null;
            }
            if (payload.TryGetProperty("data", out var data) && data.TryGetProperty("email_id", out var eid))
                messageId = eid.GetString();
        }
        else if (provider.Equals("afromessage", StringComparison.OrdinalIgnoreCase))
        {
            if (payload.TryGetProperty("message_id", out var mid)) messageId = mid.GetString();
            if (payload.TryGetProperty("status", out var st))
            {
                var stStr = st.GetString()?.ToLowerInvariant();
                status = stStr is "delivered" or "sent" ? "Delivered"
                    : stStr is "failed" or "rejected" ? "Failed"
                    : null;
            }
        }

        if (!string.IsNullOrWhiteSpace(messageId) && !string.IsNullOrWhiteSpace(status))
        {
            var connStr = configuration.GetConnectionString("DefaultConnection");
            await using var conn = new NpgsqlConnection(connStr);
            await conn.ExecuteAsync(
                """
                UPDATE collab.notification_delivery_logs
                SET status = @Status,
                    delivered_at = CASE WHEN @Status = 'Delivered' THEN NOW() ELSE delivered_at END
                WHERE provider_message_id = @MessageId
                """,
                new { Status = status, MessageId = messageId });
        }

        return Ok(new { received = true });
    }
}
