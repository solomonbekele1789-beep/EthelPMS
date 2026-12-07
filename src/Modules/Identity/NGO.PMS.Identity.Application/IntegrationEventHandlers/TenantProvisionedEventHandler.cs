using MediatR;
using NGO.PMS.Contracts.IntegrationEvents.PlatformAdmin;

namespace NGO.PMS.Identity.Application.IntegrationEventHandlers;

/// <summary>
/// Sends a password-setup email to the new tenant admin after a tenant is provisioned.
/// No-ops gracefully when AdminSetupToken is absent (e.g., admin set a password directly).
/// </summary>
public sealed class TenantProvisionedEventHandler
    : INotificationHandler<TenantProvisionedIntegrationEvent>
{
    private readonly IEmailService _emailService;

    public TenantProvisionedEventHandler(IEmailService emailService)
        => _emailService = emailService;

    public async Task Handle(
        TenantProvisionedIntegrationEvent notification,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(notification.AdminSetupToken))
            return;

        await _emailService.SendPasswordSetupEmailAsync(
            notification.AdminEmail,
            "Admin",
            notification.AdminSetupToken,
            ct);
    }
}
