using MediatR;
using NGO.PMS.Contracts.IntegrationEvents.Projects;
using NGO.PMS.FundAccounting.Application.Abstractions;
using NGO.PMS.FundAccounting.Domain.Entities;

namespace NGO.PMS.FundAccounting.Application.IntegrationEventHandlers;

/// <summary>
/// Consumes ProjectApprovedIntegrationEvent and creates a draft budget for the
/// approved project in FundAccounting so finance staff can add budget lines.
/// Idempotent: skips creation if a budget for the project already exists.
/// </summary>
public sealed class ProjectApprovedEventHandler
    : INotificationHandler<ProjectApprovedIntegrationEvent>
{
    private readonly IFundAccountingDbContext _db;

    public ProjectApprovedEventHandler(IFundAccountingDbContext db) => _db = db;

    public async Task Handle(
        ProjectApprovedIntegrationEvent notification,
        CancellationToken ct)
    {
        // Guard: only create a budget once per project.
        var alreadyExists = _db.Budgets.Any(b => b.ProjectId == notification.ProjectId);
        if (alreadyExists)
            return;

        var fiscalYear = notification.StartDate.HasValue
            ? notification.StartDate.Value.Year
            : DateTimeOffset.UtcNow.Year;

        var budget = Budget.Create(
            title:        $"{notification.Code} — Initial Budget ({fiscalYear})",
            projectId:    notification.ProjectId,
            fiscalYear:   fiscalYear,
            currencyCode: "ETB",
            exchangeRate: 1m,
            orgId:        notification.OrganizationId);

        _db.Budgets.Add(budget);
        await _db.SaveChangesAsync(ct);
    }
}
