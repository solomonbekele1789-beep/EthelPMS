using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NGO.PMS.Notifications.Application.Services;
using System.Text;
using System.Text.Json;

namespace NGO.PMS.Notifications.Infrastructure.Services;

public class HttpSmsSender : ISmsSender
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<HttpSmsSender> _logger;

    public HttpSmsSender(HttpClient httpClient, IConfiguration configuration, ILogger<HttpSmsSender> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<bool> SendAsync(string phoneNumber, string message, CancellationToken cancellationToken = default)
    {
        try
        {
            var provider = _configuration["Sms:Provider"] ?? "EthioTelecom";
            var apiUrl = _configuration[$"Sms:{provider}:ApiUrl"];
            var apiKey = _configuration[$"Sms:{provider}:ApiKey"];
            var senderId = _configuration[$"Sms:{provider}:SenderId"];

            if (string.IsNullOrEmpty(apiUrl) || string.IsNullOrEmpty(apiKey))
            {
                _logger.LogWarning("SMS configuration missing for provider {Provider}", provider);
                return false;
            }

            var payload = new
            {
                to = phoneNumber,
                message = message,
                sender = senderId,
                apiKey = apiKey
            };

            var content = new StringContent(
                JsonSerializer.Serialize(payload),
                Encoding.UTF8,
                "application/json");

            var response = await _httpClient.PostAsync(apiUrl, content, cancellationToken);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("SMS sent successfully to {PhoneNumber}", phoneNumber);
                return true;
            }

            _logger.LogWarning("SMS send failed with status {StatusCode}", response.StatusCode);
            return false;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error sending SMS to {PhoneNumber}", phoneNumber);
            return false;
        }
    }

    public async Task<bool> SendBulkAsync(List<string> phoneNumbers, string message, CancellationToken cancellationToken = default)
    {
        var tasks = phoneNumbers.Select(phone => SendAsync(phone, message, cancellationToken));
        var results = await Task.WhenAll(tasks);
        return results.All(r => r);
    }
}

public class NullSmsSender : ISmsSender
{
    private readonly ILogger<NullSmsSender> _logger;

    public NullSmsSender(ILogger<NullSmsSender> logger)
    {
        _logger = logger;
    }

    public Task<bool> SendAsync(string phoneNumber, string message, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("[NULL SMS] Would send to {PhoneNumber}: {Message}", phoneNumber, message);
        return Task.FromResult(true);
    }

    public Task<bool> SendBulkAsync(List<string> phoneNumbers, string message, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("[NULL SMS] Would send bulk to {Count} recipients: {Message}", phoneNumbers.Count, message);
        return Task.FromResult(true);
    }
}
