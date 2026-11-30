namespace NGO.PMS.Contracts.IntegrationEvents.Procurement;

/// <summary>
/// Published when a purchase order is approved by an authorised officer.
/// Consumed by: FundAccounting (create budget commitment / payable bill).
/// </summary>
public sealed record PurchaseOrderApprovedIntegrationEvent : IntegrationEvent
{
    public Guid PurchaseOrderId { get; init; }
    public Guid? ProjectId { get; init; }
    public Guid? BudgetLineId { get; init; }
    public decimal TotalAmount { get; init; }
    public string Currency { get; init; } = "ETB";
    public DateTimeOffset ApprovedAt { get; init; }
    public Guid TenantId { get; init; }
}
