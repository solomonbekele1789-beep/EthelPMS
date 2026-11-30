using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Contracts.IntegrationEvents.FundAccounting;
using NGO.PMS.FundAccounting.Application.Abstractions;
using NGO.PMS.FundAccounting.Domain.Events;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Outbox;

namespace NGO.PMS.FundAccounting.Application.EventHandlers;

/// <summary>
/// Writes a BudgetApprovedIntegrationEvent to the outbox when a budget is approved.
/// Consumed by: Projects (allocate budget), Planning (unlock budget-linked plans),
/// Reporting (budget vs actuals baseline).
/// </summary>
public sealed class BudgetApprovedEventHandler : INotificationHandler<BudgetApprovedEvent>
{
    private readonly IFundAccountingDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public BudgetApprovedEventHandler(IFundAccountingDbContext db, ICurrentUserService currentUser)
    {
        _db          = db;
        _currentUser = currentUser;
    }

    public async Task Handle(BudgetApprovedEvent notification, CancellationToken ct)
    {
        var budget = await _db.Budgets
            .AsNoTracking()
            .FirstOrDefaultAsync(b => b.Id == notification.BudgetId, ct);

        var integrationEvent = new BudgetApprovedIntegrationEvent
        {
            BudgetId       = notification.BudgetId,
            ProjectId      = notification.ProjectId,
            FiscalYear     = budget?.FiscalYear ?? DateTime.UtcNow.Year,
            OrganizationId = _currentUser.OrganizationId,
        };

        await _db.OutboxMessages.AddAsync(OutboxMessage.From(integrationEvent), ct);
    }
}
