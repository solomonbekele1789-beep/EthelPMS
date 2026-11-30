namespace NGO.PMS.Notifications.Application.Services;

public interface ISmsSender
{
    Task<bool> SendAsync(string phoneNumber, string message, CancellationToken cancellationToken = default);
    Task<bool> SendBulkAsync(List<string> phoneNumbers, string message, CancellationToken cancellationToken = default);
}

public class SmsMessage
{
    public string PhoneNumber { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTime SentAt { get; set; }
    public bool IsDelivered { get; set; }
}
