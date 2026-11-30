using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.Travel.Domain.Enums;

namespace NGO.PMS.Travel.Domain.Entities;

public class ExpenseSettlement : AuditableEntity
{
    public string SettlementNumber { get; private set; } = string.Empty;
    public Guid TravelRequestId { get; private set; }
    public Guid? TravelAdvanceId { get; private set; }
    public decimal ActualPerDiem { get; private set; }
    public decimal ActualTransport { get; private set; }
    public decimal ActualLodging { get; private set; }
    public decimal OtherExpenses { get; private set; }
    public decimal TotalActualExpense => ActualPerDiem + ActualTransport + ActualLodging + OtherExpenses;
    public decimal AdvanceDeducted { get; private set; }
    public decimal NetPayableToEmployee { get; private set; }
    public decimal NetRefundableByEmployee { get; private set; }
    public SettlementStatus Status { get; private set; }
    public Guid? ApprovedBy { get; private set; }
    public DateTime? ApprovedAt { get; private set; }
    public Guid OrganizationId { get; private set; }

    public TravelRequest? TravelRequest { get; private set; }
    public TravelAdvance? TravelAdvance { get; private set; }
    public List<SettlementLineItem> LineItems { get; private set; } = new();

    private ExpenseSettlement() { }

    public static ExpenseSettlement Create(
        string settlementNumber,
        Guid travelRequestId,
        Guid? travelAdvanceId,
        decimal actualPerDiem,
        decimal actualTransport,
        decimal actualLodging,
        decimal otherExpenses,
        decimal advanceDeducted,
        Guid organizationId)
    {
        var settlement = new ExpenseSettlement
        {
            Id = Guid.NewGuid(),
            SettlementNumber = settlementNumber,
            TravelRequestId = travelRequestId,
            TravelAdvanceId = travelAdvanceId,
            ActualPerDiem = actualPerDiem,
            ActualTransport = actualTransport,
            ActualLodging = actualLodging,
            OtherExpenses = otherExpenses,
            AdvanceDeducted = advanceDeducted,
            Status = SettlementStatus.Draft,
            OrganizationId = organizationId
        };

        settlement.CalculateNetAmount();
        return settlement;
    }

    public void AddLineItem(SettlementLineItem lineItem)
    {
        LineItems.Add(lineItem);
    }

    public void CalculateNetAmount()
    {
        var total = TotalActualExpense;
        var net = total - AdvanceDeducted;

        if (net > 0)
        {
            NetPayableToEmployee = net;
            NetRefundableByEmployee = 0;
        }
        else
        {
            NetPayableToEmployee = 0;
            NetRefundableByEmployee = Math.Abs(net);
        }
    }

    public void Submit()
    {
        if (Status != SettlementStatus.Draft)
            throw new InvalidOperationException("Only draft settlements can be submitted.");

        Status = SettlementStatus.Submitted;
    }

    public void Approve(Guid approverId)
    {
        if (Status != SettlementStatus.Submitted)
            throw new InvalidOperationException("Only submitted settlements can be approved.");

        Status = SettlementStatus.Approved;
        ApprovedBy = approverId;
        ApprovedAt = DateTime.UtcNow;
    }

    public void MarkReimbursed()
    {
        if (Status != SettlementStatus.Approved)
            throw new InvalidOperationException("Only approved settlements can be marked as reimbursed.");

        Status = SettlementStatus.ReimbursedOrRefunded;
    }
}

public class SettlementLineItem : BaseEntity
{
    public Guid ExpenseSettlementId { get; private set; }
    public DateTime ExpenseDate { get; private set; }
    public string Category { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public decimal Amount { get; private set; }
    public Guid? ReceiptDocumentId { get; private set; }

    private SettlementLineItem() { }

    public static SettlementLineItem Create(
        Guid expenseSettlementId,
        DateTime expenseDate,
        string category,
        string description,
        decimal amount,
        Guid? receiptDocumentId)
    {
        return new SettlementLineItem
        {
            Id = Guid.NewGuid(),
            ExpenseSettlementId = expenseSettlementId,
            ExpenseDate = expenseDate,
            Category = category,
            Description = description,
            Amount = amount,
            ReceiptDocumentId = receiptDocumentId
        };
    }
}
