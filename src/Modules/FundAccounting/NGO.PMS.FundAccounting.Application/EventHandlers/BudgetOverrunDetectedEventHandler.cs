using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Contracts.IntegrationEvents.FundAccounting;
using NGO.PMS.FundAccounting.Application.Abstractions;
using NGO.PMS.FundAccounting.Domain.Events;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Outbox;

namespace NGO.PMS.FundAccounting.Application.EventHandlers;

/// <summary>
/// Writes a BudgetExceededIntegrationEvent to the outbox when spending exceeds budget.
/// Consumed by: Notifications (alert finance manager), Projects (flag budget overrun),
/// Reporting (variance report).
/// </summary>
public sealed class BudgetOverrunDetectedEventHandler : INotificationHandler<BudgetOverrunDetectedEvent>
{
    private readonly IFundAccountingDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public BudgetOverrunDetectedEventHandler(IFundAccountingDbContext db, ICurrentUserService currentUser)
    {
        _db          = db;
        _currentUser = currentUser;
    }

    public async Task Handle(BudgetOverrunDetectedEvent notification, CancellationToken ct)
    {
        // Resolve the project id via the budget that owns this line
        var budgetLine = await _db.BudgetLines
            .AsNoTracking()
            .FirstOrDefaultAsync(bl => bl.Id == notification.BudgetLineId, ct);

        Guid projectId = Guid.Empty;
        if (budgetLine is not null)
        {
            var budget = await _db.Budgets
                .AsNoTracking()
                .FirstOrDefaultAsync(b => b.Id == budgetLine.BudgetId, ct);
            projectId = budget?.ProjectId ?? Guid.Empty;
        }

        var integrationEvent = new BudgetExceededIntegrationEvent
        {
            ProjectId      = projectId,
            BudgetLineId   = notification.BudgetLineId,
            BudgetedAmount = notification.BudgetAmount,
            ActualAmount   = notification.ActualAmount,
            BudgetLineName = budgetLine?.Description,
            OrganizationId = _currentUser.OrganizationId
        };

        await _db.OutboxMessages.AddAsync(OutboxMessage.From(integrationEvent), ct);
    }
}
