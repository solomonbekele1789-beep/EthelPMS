using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Travel.Domain.Entities;

public class TravelAdvance : AuditableEntity
{
    public string AdvanceNumber { get; private set; } = string.Empty;
    public Guid TravelRequestId { get; private set; }
    public Guid EmployeeId { get; private set; }
    public decimal AmountIssued { get; private set; }
    public string CurrencyCode { get; private set; } = "ETB";
    public DateTime IssuedDate { get; private set; }
    public Guid? CashTransactionId { get; private set; }
    public bool IsSettled { get; private set; }
    public Guid OrganizationId { get; private set; }

    public TravelRequest? TravelRequest { get; private set; }

    private TravelAdvance() { }

    public static TravelAdvance Create(
        string advanceNumber,
        Guid travelRequestId,
        Guid employeeId,
        decimal amountIssued,
        string currencyCode,
        DateTime issuedDate,
        Guid? cashTransactionId,
        Guid organizationId)
    {
        var advance = new TravelAdvance
        {
            Id = Guid.NewGuid(),
            AdvanceNumber = advanceNumber,
            TravelRequestId = travelRequestId,
            EmployeeId = employeeId,
            AmountIssued = amountIssued,
            CurrencyCode = currencyCode,
            IssuedDate = issuedDate,
            CashTransactionId = cashTransactionId,
            IsSettled = false,
            OrganizationId = organizationId
        };

        return advance;
    }

    public void MarkAsSettled()
    {
        IsSettled = true;
    }
}
