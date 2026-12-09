namespace NGO.PMS.Notifications.Application.Abstractions;

public sealed record ProviderCredentials(
    string ProviderName,
    string ApiKey,
    string SenderIdentity,
    string? SenderDisplayName,
    Dictionary<string, string> ExtraConfig);

public sealed record ProviderSendResult(
    bool Success,
    string? ProviderMessageId = null,
    int SmsSegments = 0,
    string? ErrorCode = null,
    string? ErrorMessage = null);

public sealed record EmailDispatchMessage(
    string ToEmail,
    string? ToName,
    string Subject,
    string HtmlBody,
    string PlainTextBody);

public sealed record SmsDispatchMessage(
    string ToPhoneE164,
    string Body);

public interface IEmailProviderAdapter
{
    string ProviderKey { get; }
    Task<ProviderSendResult> SendAsync(ProviderCredentials credentials, EmailDispatchMessage message, CancellationToken ct = default);
}

public interface ISmsProviderAdapter
{
    string ProviderKey { get; }
    Task<ProviderSendResult> SendAsync(ProviderCredentials credentials, SmsDispatchMessage message, CancellationToken ct = default);
}
