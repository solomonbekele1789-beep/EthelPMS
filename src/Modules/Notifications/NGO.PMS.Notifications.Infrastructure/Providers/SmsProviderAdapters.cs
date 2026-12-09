using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using NGO.PMS.Notifications.Application.Abstractions;
using NGO.PMS.Notifications.Infrastructure.Services;

namespace NGO.PMS.Notifications.Infrastructure.Providers;

public sealed class AfroMessageSmsAdapter(IHttpClientFactory httpClientFactory) : ISmsProviderAdapter
{
    public string ProviderKey => "afromessage";

    public async Task<ProviderSendResult> SendAsync(ProviderCredentials credentials, SmsDispatchMessage message, CancellationToken ct = default)
    {
        try
        {
            var segments = PhoneAndTextUtilities.CalculateSmsSegments(message.Body);
            var client = httpClientFactory.CreateClient("NotificationProviders");
            using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.afromessage.com/api/send");
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credentials.ApiKey);

            var payload = new Dictionary<string, object?>
            {
                ["to"] = message.ToPhoneE164,
                ["message"] = message.Body,
                ["sender"] = credentials.SenderIdentity
            };
            if (credentials.ExtraConfig.TryGetValue("identifierId", out var idFrom) && !string.IsNullOrWhiteSpace(idFrom))
                payload["from"] = idFrom;
            if (credentials.ExtraConfig.TryGetValue("callbackUrl", out var cb) && !string.IsNullOrWhiteSpace(cb))
                payload["callback"] = cb;

            req.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            using var resp = await client.SendAsync(req, ct);
            var body = await resp.Content.ReadAsStringAsync(ct);

            if (!resp.IsSuccessStatusCode)
                return new ProviderSendResult(false, SmsSegments: segments, ErrorCode: ((int)resp.StatusCode).ToString(), ErrorMessage: body);

            string? msgId = null;
            try
            {
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("response", out var r) && r.TryGetProperty("message_id", out var mid))
                    msgId = mid.GetString();
            }
            catch { }

            return new ProviderSendResult(true, ProviderMessageId: msgId, SmsSegments: segments);
        }
        catch (Exception ex)
        {
            return new ProviderSendResult(false, ErrorCode: "AFROMESSAGE_EXCEPTION", ErrorMessage: ex.Message);
        }
    }
}

public sealed class GeezSmsAdapter(IHttpClientFactory httpClientFactory) : ISmsProviderAdapter
{
    public string ProviderKey => "geezsms";

    public async Task<ProviderSendResult> SendAsync(ProviderCredentials credentials, SmsDispatchMessage message, CancellationToken ct = default)
    {
        try
        {
            var segments = PhoneAndTextUtilities.CalculateSmsSegments(message.Body);
            var client = httpClientFactory.CreateClient("NotificationProviders");
            using var req = new HttpRequestMessage(HttpMethod.Post, "https://api.geezsms.com/api/v1/sms/send");
            req.Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["token"] = credentials.ApiKey,
                ["phone"] = message.ToPhoneE164,
                ["msg"] = message.Body,
                ["shortcode_id"] = credentials.SenderIdentity
            });

            using var resp = await client.SendAsync(req, ct);
            var body = await resp.Content.ReadAsStringAsync(ct);
            if (!resp.IsSuccessStatusCode)
                return new ProviderSendResult(false, SmsSegments: segments, ErrorCode: ((int)resp.StatusCode).ToString(), ErrorMessage: body);

            return new ProviderSendResult(true, ProviderMessageId: Guid.NewGuid().ToString("N"), SmsSegments: segments);
        }
        catch (Exception ex)
        {
            return new ProviderSendResult(false, ErrorCode: "GEEZSMS_EXCEPTION", ErrorMessage: ex.Message);
        }
    }
}

public sealed class EthioTelecomSmsAdapter(IHttpClientFactory httpClientFactory) : ISmsProviderAdapter
{
    public string ProviderKey => "ethiotelecom";

    public async Task<ProviderSendResult> SendAsync(ProviderCredentials credentials, SmsDispatchMessage message, CancellationToken ct = default)
    {
        try
        {
            var segments = PhoneAndTextUtilities.CalculateSmsSegments(message.Body);
            var baseUrl = credentials.ExtraConfig.GetValueOrDefault("baseUrl");
            if (string.IsNullOrWhiteSpace(baseUrl))
                return new ProviderSendResult(false, SmsSegments: segments, ErrorCode: "ETHIOTELECOM_CONFIG", ErrorMessage: "baseUrl is required in extraConfig.");

            var client = httpClientFactory.CreateClient("NotificationProviders");
            using var req = new HttpRequestMessage(HttpMethod.Post, baseUrl);
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credentials.ApiKey);
            var payload = new { to = message.ToPhoneE164, message = message.Body, sender = credentials.SenderIdentity };
            req.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            using var resp = await client.SendAsync(req, ct);
            var body = await resp.Content.ReadAsStringAsync(ct);
            if (!resp.IsSuccessStatusCode)
                return new ProviderSendResult(false, SmsSegments: segments, ErrorCode: ((int)resp.StatusCode).ToString(), ErrorMessage: body);

            return new ProviderSendResult(true, ProviderMessageId: Guid.NewGuid().ToString("N"), SmsSegments: segments);
        }
        catch (Exception ex)
        {
            return new ProviderSendResult(false, ErrorCode: "ETHIOTELECOM_EXCEPTION", ErrorMessage: ex.Message);
        }
    }
}

public sealed class AfricasTalkingSmsAdapter(IHttpClientFactory httpClientFactory) : ISmsProviderAdapter
{
    public string ProviderKey => "africastalking";

    public async Task<ProviderSendResult> SendAsync(ProviderCredentials credentials, SmsDispatchMessage message, CancellationToken ct = default)
    {
        try
        {
            var segments = PhoneAndTextUtilities.CalculateSmsSegments(message.Body);
            var username = credentials.ExtraConfig.GetValueOrDefault("username") ?? "sandbox";
            var endpoint = string.Equals(username, "sandbox", StringComparison.OrdinalIgnoreCase)
                ? "https://api.sandbox.africastalking.com/version1/messaging"
                : "https://api.africastalking.com/version1/messaging";

            var client = httpClientFactory.CreateClient("NotificationProviders");
            using var req = new HttpRequestMessage(HttpMethod.Post, endpoint);
            req.Headers.Add("apiKey", credentials.ApiKey);
            req.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            var form = new Dictionary<string, string>
            {
                ["username"] = username,
                ["to"] = message.ToPhoneE164,
                ["message"] = message.Body
            };
            if (!string.IsNullOrWhiteSpace(credentials.SenderIdentity))
                form["from"] = credentials.SenderIdentity;

            req.Content = new FormUrlEncodedContent(form);
            using var resp = await client.SendAsync(req, ct);
            var body = await resp.Content.ReadAsStringAsync(ct);
            if (!resp.IsSuccessStatusCode)
                return new ProviderSendResult(false, SmsSegments: segments, ErrorCode: ((int)resp.StatusCode).ToString(), ErrorMessage: body);

            return new ProviderSendResult(true, ProviderMessageId: Guid.NewGuid().ToString("N"), SmsSegments: segments);
        }
        catch (Exception ex)
        {
            return new ProviderSendResult(false, ErrorCode: "AFRICASTALKING_EXCEPTION", ErrorMessage: ex.Message);
        }
    }
}

public sealed class TwilioSmsAdapter(IHttpClientFactory httpClientFactory) : ISmsProviderAdapter
{
    public string ProviderKey => "twilio";

    public async Task<ProviderSendResult> SendAsync(ProviderCredentials credentials, SmsDispatchMessage message, CancellationToken ct = default)
    {
        try
        {
            var segments = PhoneAndTextUtilities.CalculateSmsSegments(message.Body);
            var accountSid = credentials.ExtraConfig.GetValueOrDefault("accountSid");
            if (string.IsNullOrWhiteSpace(accountSid))
                return new ProviderSendResult(false, SmsSegments: segments, ErrorCode: "TWILIO_CONFIG", ErrorMessage: "accountSid is required in extraConfig.");

            var client = httpClientFactory.CreateClient("NotificationProviders");
            var url = $"https://api.twilio.com/2010-04-01/Accounts/{accountSid}/Messages.json";
            using var req = new HttpRequestMessage(HttpMethod.Post, url);
            var auth = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{accountSid}:{credentials.ApiKey}"));
            req.Headers.Authorization = new AuthenticationHeaderValue("Basic", auth);

            req.Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["To"] = message.ToPhoneE164,
                ["From"] = credentials.SenderIdentity,
                ["Body"] = message.Body
            });

            using var resp = await client.SendAsync(req, ct);
            var body = await resp.Content.ReadAsStringAsync(ct);
            if (!resp.IsSuccessStatusCode)
                return new ProviderSendResult(false, SmsSegments: segments, ErrorCode: ((int)resp.StatusCode).ToString(), ErrorMessage: body);

            string? sid = null;
            try
            {
                using var doc = JsonDocument.Parse(body);
                if (doc.RootElement.TryGetProperty("sid", out var s)) sid = s.GetString();
            }
            catch { }

            return new ProviderSendResult(true, ProviderMessageId: sid, SmsSegments: segments);
        }
        catch (Exception ex)
        {
            return new ProviderSendResult(false, ErrorCode: "TWILIO_EXCEPTION", ErrorMessage: ex.Message);
        }
    }
}
