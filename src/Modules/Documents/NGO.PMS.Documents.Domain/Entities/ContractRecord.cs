using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Documents.Domain.Entities;

public enum ContractCategory
{
    Donor = 1,
    Supplier = 2,
    Partner = 3,
    Employment = 4,
    Lease = 5
}

public class ContractRecord : AuditableEntity, ISoftDeletable
{
    public string ContractNumber { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public ContractCategory ContractCategory { get; private set; }
    public string CounterpartyName { get; private set; } = string.Empty;
    public Guid? ReferenceEntityId { get; private set; }
    public DateTime StartDate { get; private set; }
    public DateTime EndDate { get; private set; }
    public int RenewalNoticeDays { get; private set; }
    public decimal? ContractValue { get; private set; }
    public string? CurrencyCode { get; private set; }
    public bool AutoRenew { get; private set; }
    public string Status { get; private set; } = "Active";
    public Guid? DocumentId { get; private set; }
    public Guid OrganizationId { get; private set; }

    // ISoftDeletable
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    private ContractRecord() { }

    public static ContractRecord Create(
        string contractNumber,
        string title,
        ContractCategory category,
        string counterpartyName,
        DateTime startDate,
        DateTime endDate,
        int renewalNoticeDays,
        Guid organizationId,
        Guid? referenceEntityId = null,
        decimal? contractValue = null,
        string? currencyCode = null,
        bool autoRenew = false,
        Guid? documentId = null)
    {
        return new ContractRecord
        {
            Id = Guid.NewGuid(),
            ContractNumber = contractNumber,
            Title = title,
            ContractCategory = category,
            CounterpartyName = counterpartyName,
            ReferenceEntityId = referenceEntityId,
            StartDate = startDate,
            EndDate = endDate,
            RenewalNoticeDays = renewalNoticeDays,
            ContractValue = contractValue,
            CurrencyCode = currencyCode,
            AutoRenew = autoRenew,
            Status = "Active",
            DocumentId = documentId,
            OrganizationId = organizationId
        };
    }

    public bool IsExpiringSoon(int daysAhead = 30)
    {
        return Status == "Active" && (EndDate - DateTime.UtcNow).TotalDays <= daysAhead;
    }

    public void Renew(DateTime newEndDate)
    {
        if (Status != "Active")
            throw new InvalidOperationException("Only active contracts can be renewed.");

        EndDate = newEndDate;
    }

    public void Terminate()
    {
        Status = "Terminated";
    }
}
