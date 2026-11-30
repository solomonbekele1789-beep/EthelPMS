using NGO.PMS.FundAccounting.Domain.Enums;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.FundAccounting.Domain.Entities;

public class ReceivableInvoice : AuditableEntity
{
    public string InvoiceNumber { get; private set; } = null!;
    public string PayerName { get; private set; } = null!;
    public Guid? DonorId { get; private set; }
    public Guid? GrantId { get; private set; }
    public DateTime InvoiceDate { get; private set; }
    public DateTime DueDate { get; private set; }
    public decimal Amount { get; private set; }
    public decimal ReceivedAmount { get; private set; }
    public string CurrencyCode { get; private set; } = "ETB";
    public string Description { get; private set; } = null!;
    public Guid? FundCodeId { get; private set; }
    public Guid? ProjectId { get; private set; }
    public SubLedgerEntryStatus Status { get; private set; }
    public Guid OrganizationId { get; set; }

    public decimal BalanceDue => Amount - ReceivedAmount;

    private ReceivableInvoice() { }

    public static ReceivableInvoice Create(
        string invoiceNumber,
        string payerName,
        DateTime invoiceDate,
        DateTime dueDate,
        decimal amount,
        string currencyCode,
        string description,
        Guid organizationId,
        Guid? donorId = null,
        Guid? grantId = null,
        Guid? fundCodeId = null,
        Guid? projectId = null)
    {
        if (amount <= 0)
            throw new ArgumentOutOfRangeException(nameof(amount), "Invoice amount must be positive.");
        if (dueDate.Date < invoiceDate.Date)
            throw new ArgumentException("Due date cannot precede invoice date.", nameof(dueDate));

        return new ReceivableInvoice
        {
            InvoiceNumber = invoiceNumber.Trim().ToUpperInvariant(),
            PayerName = payerName.Trim(),
            DonorId = donorId,
            GrantId = grantId,
            InvoiceDate = DateTime.SpecifyKind(invoiceDate, DateTimeKind.Utc),
            DueDate = DateTime.SpecifyKind(dueDate, DateTimeKind.Utc),
            Amount = amount,
            ReceivedAmount = 0m,
            CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "ETB" : currencyCode.Trim().ToUpperInvariant(),
            Description = description.Trim(),
            FundCodeId = fundCodeId,
            ProjectId = projectId,
            Status = SubLedgerEntryStatus.Approved,
            OrganizationId = organizationId
        };
    }

    public void RecordReceipt(decimal receiptAmount)
    {
        if (Status == SubLedgerEntryStatus.Voided)
            throw new InvalidOperationException("Cannot record receipt on a voided invoice.");
        if (receiptAmount <= 0)
            throw new ArgumentOutOfRangeException(nameof(receiptAmount), "Receipt amount must be positive.");
        if (ReceivedAmount + receiptAmount > Amount)
            throw new InvalidOperationException("Receipt exceeds remaining receivable balance.");

        ReceivedAmount += receiptAmount;
        Status = ReceivedAmount >= Amount ? SubLedgerEntryStatus.Paid : SubLedgerEntryStatus.PartiallyPaid;
    }

    public void Void()
    {
        if (ReceivedAmount > 0)
            throw new InvalidOperationException("Cannot void an invoice that has recorded receipts.");
        Status = SubLedgerEntryStatus.Voided;
    }
}
