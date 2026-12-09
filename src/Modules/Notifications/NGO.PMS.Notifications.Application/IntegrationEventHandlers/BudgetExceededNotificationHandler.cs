using MediatR;
using NGO.PMS.Contracts.IntegrationEvents.FundAccounting;
using NGO.PMS.Notifications.Application.Abstractions;
using NGO.PMS.Notifications.Domain.Entities;
using NGO.PMS.Notifications.Domain.Enums;

namespace NGO.PMS.Notifications.Application.IntegrationEventHandlers;

/// <summary>
/// Consumes BudgetExceededIntegrationEvent, creates an urgent in-app notification,
/// and dispatches Email and SMS alerts via the tenant's configured providers.
/// </summary>
public sealed class BudgetExceededNotificationHandler
    : INotificationHandler<BudgetExceededIntegrationEvent>
{
    private readonly INotificationsDbContext _db;
    private readonly INotificationDeliveryDispatcher? _dispatcher;

    public BudgetExceededNotificationHandler(
        INotificationsDbContext db,
        INotificationDeliveryDispatcher? dispatcher = null)
    {
        _db = db;
        _dispatcher = dispatcher;
    }

    public async Task Handle(BudgetExceededIntegrationEvent notification, CancellationToken ct)
    {
        var lineName = string.IsNullOrWhiteSpace(notification.BudgetLineName)
            ? "a budget line"
            : $"\"{notification.BudgetLineName}\"";

        var overspendAmount = notification.ActualAmount - notification.BudgetedAmount;
        var body = $"Budget exceeded for {lineName}. " +
                   $"Budgeted: {notification.BudgetedAmount:N2}, " +
                   $"Actual: {notification.ActualAmount:N2} " +
                   $"(overspend of {overspendAmount:N2}).";

        var actionUrl = notification.ProjectId != Guid.Empty
            ? $"/fund-accounting/budgets?projectId={notification.ProjectId}"
            : "/fund-accounting/budgets";

        if (notification.ProjectManagerId.HasValue && notification.ProjectManagerId != Guid.Empty)
        {
            var pmNotif = Notification.Create(
                recipientUserId: notification.ProjectManagerId.Value,
                eventType:       "budget.exceeded",
                title:           "Budget Exceeded",
                body:            body,
                channel:         NotificationChannel.InApp,
                priority:        NotificationPriority.High,
                actionUrl:       actionUrl,
                entityId:        notification.BudgetLineId.ToString(),
                entityType:      "BudgetLine");

            await _db.Notifications.AddAsync(pmNotif, ct);
            await _db.SaveChangesAsync(ct);

            if (_dispatcher is not null)
            {
                await _dispatcher.DispatchAsync(new ExternalNotificationRequest(
                    TenantId: notification.OrganizationId == Guid.Empty ? null : notification.OrganizationId,
                    NotificationId: pmNotif.Id,
                    RecipientUserId: notification.ProjectManagerId.Value,
                    RecipientEmail: null,
                    RecipientPhone: null,
                    EventType: "budget.exceeded",
                    Title: "Urgent: Budget Exceeded",
                    Body: body,
                    SendEmail: true,
                    SendSms: true,
                    IsUrgent: true), ct);
            }
            return;
        }

        await _db.SaveChangesAsync(ct);
    }
}
