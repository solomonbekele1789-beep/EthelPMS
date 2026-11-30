using NGO.PMS.Travel.Domain.Enums;

namespace NGO.PMS.Travel.Application.DTOs;

public record PerDiemRateDto
{
    public Guid Id { get; init; }
    public string Code { get; init; } = string.Empty;
    public string LocationName { get; init; } = string.Empty;
    public TravelType TravelType { get; init; }
    public decimal DailyLodgingRate { get; init; }
    public decimal DailyMealRate { get; init; }
    public decimal DailyIncidentalRate { get; init; }
    public decimal TotalDailyRate { get; init; }
    public string CurrencyCode { get; init; } = "ETB";
    public DateTime EffectiveFrom { get; init; }
    public DateTime? EffectiveTo { get; init; }
    public bool IsActive { get; init; }
}

public record TravelRequestDto
{
    public Guid Id { get; init; }
    public string RequestNumber { get; init; } = string.Empty;
    public Guid EmployeeId { get; init; }
    public Guid UserId { get; init; }
    public Guid? ProjectId { get; init; }
    public Guid? FundCodeId { get; init; }
    public TravelType TravelType { get; init; }
    public TransportMode TransportMode { get; init; }
    public string Origin { get; init; } = string.Empty;
    public string Destination { get; init; } = string.Empty;
    public DateTime DepartureDate { get; init; }
    public DateTime ReturnDate { get; init; }
    public int TotalDays { get; init; }
    public string Purpose { get; init; } = string.Empty;
    public decimal EstimatedPerDiem { get; init; }
    public decimal EstimatedTransportCost { get; init; }
    public decimal TotalEstimatedCost { get; init; }
    public decimal RequestedAdvanceAmount { get; init; }
    public string CurrencyCode { get; init; } = "ETB";
    public TravelRequestStatus Status { get; init; }
    public Guid? ApprovedBy { get; init; }
    public DateTime? ApprovedAt { get; init; }
    public string? RejectionReason { get; init; }
}

public record TravelAdvanceDto
{
    public Guid Id { get; init; }
    public string AdvanceNumber { get; init; } = string.Empty;
    public Guid TravelRequestId { get; init; }
    public Guid EmployeeId { get; init; }
    public decimal AmountIssued { get; init; }
    public string CurrencyCode { get; init; } = "ETB";
    public DateTime IssuedDate { get; init; }
    public Guid? CashTransactionId { get; init; }
    public bool IsSettled { get; init; }
}

public record ExpenseSettlementDto
{
    public Guid Id { get; init; }
    public string SettlementNumber { get; init; } = string.Empty;
    public Guid TravelRequestId { get; init; }
    public Guid? TravelAdvanceId { get; init; }
    public decimal ActualPerDiem { get; init; }
    public decimal ActualTransport { get; init; }
    public decimal ActualLodging { get; init; }
    public decimal OtherExpenses { get; init; }
    public decimal TotalActualExpense { get; init; }
    public decimal AdvanceDeducted { get; init; }
    public decimal NetPayableToEmployee { get; init; }
    public decimal NetRefundableByEmployee { get; init; }
    public SettlementStatus Status { get; init; }
    public Guid? ApprovedBy { get; init; }
    public DateTime? ApprovedAt { get; init; }
    public List<SettlementLineItemDto> LineItems { get; init; } = new();
}

public record SettlementLineItemDto
{
    public Guid Id { get; init; }
    public DateTime ExpenseDate { get; init; }
    public string Category { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public Guid? ReceiptDocumentId { get; init; }
}

public record MissionReportDto
{
    public Guid Id { get; init; }
    public Guid TravelRequestId { get; init; }
    public Guid SubmittedByUserId { get; init; }
    public DateTime SubmittedAt { get; init; }
    public string ExecutiveSummary { get; init; } = string.Empty;
    public string KeyActivitiesCompleted { get; init; } = string.Empty;
    public string ChallengesAndRisks { get; init; } = string.Empty;
    public string FollowUpActions { get; init; } = string.Empty;
    public Guid? AttachmentDocumentId { get; init; }
}
