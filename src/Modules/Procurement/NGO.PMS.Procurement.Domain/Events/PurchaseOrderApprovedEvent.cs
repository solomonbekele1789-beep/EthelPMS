using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Procurement.Domain.Events;

public sealed record PurchaseOrderApprovedEvent(
    Guid PurchaseOrderId,
    Guid? ProjectId,
    Guid? BudgetLineId,
    decimal TotalAmount,
    string Currency,
    DateTimeOffset ApprovedAt) : IDomainEvent;
