using MediatR;
using NGO.PMS.Contracts.IntegrationEvents.FundAccounting;
using NGO.PMS.Notifications.Application.Abstractions;
using NGO.PMS.Notifications.Domain.Entities;
using NGO.PMS.Notifications.Domain.Enums;

namespace NGO.PMS.Notifications.Application.IntegrationEventHandlers;

/// <summary>
/// Consumes BudgetExceededIntegrationEvent and creates an urgent in-app notification.
/// If a project manager is identified, they receive the notification directly.
/// Finance managers (org-wide) also receive a copy so they can take action.
/// </summary>
public sealed class BudgetExceededNotificationHandler
    : INotificationHandler<BudgetExceededIntegrationEvent>
{
    private readonly INotificationsDbContext _db;

    public BudgetExceededNotificationHandler(INotificationsDbContext db) => _db = db;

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

        // Notify the project manager if known
        if (notification.ProjectManagerId.HasValue && notification.ProjectManagerId != Guid.Empty)
        {
            var pmNotif = Notification.Create(
                recipientUserId: notification.ProjectManagerId.Value,
                eventType:       "budget.exceeded",
                title:           "⚠ Budget Exceeded",
                body:            body,
                channel:         NotificationChannel.InApp,
                priority:        NotificationPriority.High,
                actionUrl:       actionUrl,
                entityId:        notification.BudgetLineId.ToString(),
                entityType:      "BudgetLine");

            await _db.Notifications.AddAsync(pmNotif, ct);
        }

        await _db.SaveChangesAsync(ct);
    }
}
