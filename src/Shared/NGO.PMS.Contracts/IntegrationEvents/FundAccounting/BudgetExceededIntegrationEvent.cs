namespace NGO.PMS.Contracts.IntegrationEvents.FundAccounting;

public sealed record BudgetExceededIntegrationEvent : IntegrationEvent
{
    public Guid ProjectId { get; init; }
    public Guid BudgetLineId { get; init; }
    public decimal BudgetedAmount { get; init; }
    public decimal ActualAmount { get; init; }
    public Guid? ProjectManagerId { get; init; }
    public string? BudgetLineName { get; init; }
}
