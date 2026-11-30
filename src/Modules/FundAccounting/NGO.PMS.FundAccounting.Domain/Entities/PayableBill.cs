using NGO.PMS.FundAccounting.Domain.Enums;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.FundAccounting.Domain.Entities;

public class PayableBill : AuditableEntity
{
    public string BillNumber { get; private set; } = null!;
    public string VendorName { get; private set; } = null!;
    public Guid? SupplierId { get; private set; }
    public DateTime BillDate { get; private set; }
    public DateTime DueDate { get; private set; }
    public decimal Amount { get; private set; }
    public decimal PaidAmount { get; private set; }
    public string CurrencyCode { get; private set; } = "ETB";
    public string Description { get; private set; } = null!;
    public Guid? FundCodeId { get; private set; }
    public Guid? ProjectId { get; private set; }
    public SubLedgerEntryStatus Status { get; private set; }
    public Guid OrganizationId { get; set; }

    public decimal BalanceDue => Amount - PaidAmount;

    private PayableBill() { }

    public static PayableBill Create(
        string billNumber,
        string vendorName,
        DateTime billDate,
        DateTime dueDate,
        decimal amount,
        string currencyCode,
        string description,
        Guid organizationId,
        Guid? supplierId = null,
        Guid? fundCodeId = null,
        Guid? projectId = null)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Bill amount must be positive.");
        if (dueDate.Date < billDate.Date)
            throw new ArgumentException("Due date cannot precede bill date.", nameof(dueDate));

        return new PayableBill
        {
            BillNumber = billNumber.Trim().ToUpperInvariant(),
            VendorName = vendorName.Trim(),
            SupplierId = supplierId,
            BillDate = DateTime.SpecifyKind(billDate, DateTimeKind.Utc),
            DueDate = DateTime.SpecifyKind(dueDate, DateTimeKind.Utc),
            Amount = amount,
            PaidAmount = 0m,
            CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "ETB" : currencyCode.Trim().ToUpperInvariant(),
            Description = description.Trim(),
            FundCodeId = fundCodeId,
            ProjectId = projectId,
            Status = SubLedgerEntryStatus.Approved,
            OrganizationId = organizationId
        };
    }

    public void RecordPayment(decimal paymentAmount)
    {
        if (Status == SubLedgerEntryStatus.Voided)
            throw new InvalidOperationException("Cannot pay a voided bill.");
        if (paymentAmount <= 0)
            throw new ArgumentOutOfRangeException(nameof(paymentAmount), "Payment amount must be positive.");
        if (PaidAmount + paymentAmount > Amount)
            throw new InvalidOperationException("Payment exceeds remaining bill balance.");

        PaidAmount += paymentAmount;
        Status = PaidAmount >= Amount ? SubLedgerEntryStatus.Paid : SubLedgerEntryStatus.PartiallyPaid;
    }

    public void Void()
    {
        if (PaidAmount > 0)
            throw new InvalidOperationException("Cannot void a bill that has recorded payments.");
        Status = SubLedgerEntryStatus.Voided;
    }
}
