using MediatR;

namespace NGO.PMS.Procurement.Application.Commands.PurchaseOrders.ApprovePurchaseOrder;

/// <summary>
/// Approves an issued purchase order, optionally linking it to a project and budget line.
/// Publishes PurchaseOrderApprovedIntegrationEvent via the Transactional Outbox.
/// </summary>
public sealed record ApprovePurchaseOrderCommand(
    Guid PurchaseOrderId,
    Guid? ProjectId = null,
    Guid? BudgetLineId = null,
    string? CurrencyCode = null) : IRequest;
