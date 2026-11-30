using MediatR;
using NGO.PMS.Contracts.IntegrationEvents.Procurement;
using NGO.PMS.FundAccounting.Application.Abstractions;
using NGO.PMS.FundAccounting.Domain.Entities;

namespace NGO.PMS.FundAccounting.Application.IntegrationEventHandlers;

/// <summary>
/// Consumes PurchaseOrderApprovedIntegrationEvent and creates a PayableBill
/// in FundAccounting to represent the budget commitment for the approved PO.
/// The bill starts in Approved status (funds are committed but not yet disbursed).
/// </summary>
public sealed class PurchaseOrderApprovedEventHandler
    : INotificationHandler<PurchaseOrderApprovedIntegrationEvent>
{
    private readonly IFundAccountingDbContext _db;

    public PurchaseOrderApprovedEventHandler(IFundAccountingDbContext db) => _db = db;

    public async Task Handle(
        PurchaseOrderApprovedIntegrationEvent notification,
        CancellationToken ct)
    {
        if (notification.TotalAmount <= 0)
            return;

        // Create a payable bill as the budget commitment for this PO.
        // Bill number uses the PO Id to allow idempotent processing.
        var billNumber = $"PO-COMMIT-{notification.PurchaseOrderId:N}".ToUpperInvariant();

        var alreadyExists = _db.PayableBills.Any(b => b.BillNumber == billNumber);
        if (alreadyExists)
            return;

        var bill = PayableBill.Create(
            billNumber:      billNumber,
            vendorName:      $"PO #{notification.PurchaseOrderId}",
            billDate:        notification.ApprovedAt.UtcDateTime,
            dueDate:         notification.ApprovedAt.UtcDateTime.AddDays(30),
            amount:          notification.TotalAmount,
            currencyCode:    notification.Currency,
            description:     $"Budget commitment for approved purchase order {notification.PurchaseOrderId}",
            organizationId:  notification.OrganizationId,
            projectId:       notification.ProjectId);

        _db.PayableBills.Add(bill);
        await _db.SaveChangesAsync(ct);
    }
}
