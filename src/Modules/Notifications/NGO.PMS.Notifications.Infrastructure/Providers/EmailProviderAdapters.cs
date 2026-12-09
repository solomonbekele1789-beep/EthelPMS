using System.Net;
using System.Net.Http.Headers;
using System.Net.Mail;
using System.Text;
using System.Text.Json;
using NGO.PMS.Notifications.Application.Abstractions;

namespace NGO.PMS.Notifications.Infrastructure.Providers;

public sealed class BrevoEmailAdapter(IHttpClientFactory httpClientFactory) : IEmailProviderAdapter
{
    public string ProviderKey => "brevo";

    public async Task<ProviderSendResult> SendAsync(ProviderCredentials credentials, EmailDispatchMessage message, CancellationToken ct = default)
    {
        try
        {
            var client = httpClientFactory.CreateClient("NotificationProviders");
            using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.brevo.com/v3/smtp/email");
            req.Headers.Add("api-key", credentials.ApiKey);
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            var payload = new
            {
                sender = new { name = credentials.SenderDisplayName ?? "EthelPMS", email = credentials.SenderIdentity },
                to = new[] { new { email = message.ToEmail, name = message.ToName ?? message.ToEmail } },
                subject = message.Subject,
                htmlContent = message.HtmlBody,
                textContent = message.PlainTextBody
            };
            req.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            using var resp = await client.SendAsync(req, ct);
            var body = await resp.Content.ReadAsStringAsync(ct);
            if (!resp.IsSuccessStatusCode)
                return new ProviderSendResult(false, ErrorCode: ((int)resp.StatusCode).ToString(), ErrorMessage: body);

            string? messageId = null;
            try
            {
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("messageId", out var mid))
                    messageId = mid.GetString();
            }
            catch { }

            return new ProviderSendResult(true, ProviderMessageId: messageId);
        }
        catch (Exception ex)
        {
            return new ProviderSendResult(false, ErrorCode: "BREVO_EXCEPTION", ErrorMessage: ex.Message);
        }
    }
}

public sealed class ResendEmailAdapter(IHttpClientFactory httpClientFactory) : IEmailProviderAdapter
{
    public string ProviderKey => "resend";

    public async Task<ProviderSendResult> SendAsync(ProviderCredentials credentials, EmailDispatchMessage message, CancellationToken ct = default)
    {
        try
        {
            var client = httpClientFactory.CreateClient("NotificationProviders");
            using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.resend.com/emails");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credentials.ApiKey);

            var from = string.IsNullOrWhiteSpace(credentials.SenderDisplayName)
                ? credentials.SenderIdentity
                : $"{credentials.SenderDisplayName} <{credentials.SenderIdentity}>";

            var payload = new
            {
                from,
                to = new[] { message.ToEmail },
                subject = message.Subject,
                html = message.HtmlBody,
                text = message.PlainTextBody
            };
            req.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            using var resp = await client.SendAsync(req, ct);
            var body = await resp.Content.ReadAsStringAsync(ct);
            if (!resp.IsSuccessStatusCode)
                return new ProviderSendResult(false, ErrorCode: ((int)resp.StatusCode).ToString(), ErrorMessage: body);

            string? messageId = null;
            try
            {
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("id", out var idEl))
                    messageId = idEl.GetString();
            }
            catch { }

            return new ProviderSendResult(true, ProviderMessageId: messageId);
        }
        catch (Exception ex)
        {
            return new ProviderSendResult(false, ErrorCode: "RESEND_EXCEPTION", ErrorMessage: ex.Message);
        }
    }
}

public sealed class SendGridEmailAdapter(IHttpClientFactory httpClientFactory) : IEmailProviderAdapter
{
    public string ProviderKey => "sendgrid";

    public async Task<ProviderSendResult> SendAsync(ProviderCredentials credentials, EmailDispatchMessage message, CancellationToken ct = default)
    {
        try
        {
            var client = httpClientFactory.CreateClient("NotificationProviders");
            using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.sendgrid.com/v3/mail/send");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credentials.ApiKey);

            var payload = new
            {
                personalizations = new[] { new { to = new[] { new { email = message.ToEmail, name = message.ToName ?? message.ToEmail } } } },
                from = new { email = credentials.SenderIdentity, name = credentials.SenderDisplayName ?? "EthelPMS" },
                subject = message.Subject,
                content = new[]
                {
                    new { type = "text/plain", value = message.PlainTextBody },
                    new { type = "text/html", value = message.HtmlBody }
                }
            };
            req.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            using var resp = await client.SendAsync(req, ct);
            if (!resp.IsSuccessStatusCode)
            {
                var body = await resp.Content.ReadAsStringAsync(ct);
                return new ProviderSendResult(false, ErrorCode: ((int)resp.StatusCode).ToString(), ErrorMessage: body);
            }

            var msgId = resp.Headers.TryGetValues("X-Message-Id", out var vals) ? vals.FirstOrDefault() : null;
            return new ProviderSendResult(true, ProviderMessageId: msgId);
        }
        catch (Exception ex)
        {
            return new ProviderSendResult(false, ErrorCode: "SENDGRID_EXCEPTION", ErrorMessage: ex.Message);
        }
    }
}

public sealed class SmtpEmailAdapter : IEmailProviderAdapter
{
    public string ProviderKey => "smtp";

    public async Task<ProviderSendResult> SendAsync(ProviderCredentials credentials, EmailDispatchMessage message, CancellationToken ct = default)
    {
        try
        {
            var host = credentials.ExtraConfig.GetValueOrDefault("smtpHost");
            if (string.IsNullOrWhiteSpace(host))
                return new ProviderSendResult(false, ErrorCode: "SMTP_CONFIG", ErrorMessage: "smtpHost is required in extraConfig.");

            var port = int.TryParse(credentials.ExtraConfig.GetValueOrDefault("smtpPort"), out var p) ? p : 587;
            var username = credentials.ExtraConfig.GetValueOrDefault("smtpUsername") ?? credentials.SenderIdentity;

            using var smtp = new SmtpClient(host, port)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(username, credentials.ApiKey)
            };

            using var mail = new MailMessage
            {
                From = new MailAddress(credentials.SenderIdentity, credentials.SenderDisplayName ?? "EthelPMS"),
                Subject = message.Subject,
                Body = message.HtmlBody,
                IsBodyHtml = true
            };
            mail.To.Add(new MailAddress(message.ToEmail, message.ToName ?? message.ToEmail));

            await smtp.SendMailAsync(mail, ct);
            return new ProviderSendResult(true, ProviderMessageId: Guid.NewGuid().ToString("N"));
        }
        catch (Exception ex)
        {
            return new ProviderSendResult(false, ErrorCode: "SMTP_EXCEPTION", ErrorMessage: ex.Message);
        }
    }
}
