namespace NGO.PMS.Notifications.Application.Abstractions;

public sealed record ExternalNotificationRequest(
    Guid? TenantId,
    Guid? NotificationId,
    Guid? RecipientUserId,
    string? RecipientEmail,
    string? RecipientPhone,
    string EventType,
    string Title,
    string Body,
    bool SendEmail,
    bool SendSms,
    bool IsSystemLevel = false,
    bool IsMandatory = false,
    bool IsUrgent = false);

public sealed record DeliveryOutcome(
    bool EmailAttempted,
    bool EmailSent,
    bool SmsAttempted,
    bool SmsSent,
    string? Note = null);

/// <summary>
/// Routes Email and SMS notifications across System Default and Per-Tenant encrypted providers
/// with quota, channel-policy, user-preference, and quiet-hours enforcement.
/// </summary>
public interface INotificationDeliveryDispatcher
{
    Task<DeliveryOutcome> DispatchAsync(ExternalNotificationRequest request, CancellationToken ct = default);
    Task<ProviderSendResult> SendDirectEmailTestAsync(ProviderCredentials credentials, string toEmail, CancellationToken ct = default);
    Task<ProviderSendResult> SendDirectSmsTestAsync(ProviderCredentials credentials, string toPhone, CancellationToken ct = default);
}
