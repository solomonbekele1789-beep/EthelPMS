using NGO.PMS.HR.Domain.Enums;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.HR.Domain.Entities;

public class EmploymentContract : AuditableEntity
{
    public string ContractNumber { get; private set; } = null!;
    public Guid EmployeeId { get; private set; }
    public Guid? ProjectId { get; private set; }
    public Guid? FundCodeId { get; private set; }
    public DateTime StartDate { get; private set; }
    public DateTime? EndDate { get; private set; }
    public decimal GrossSalary { get; private set; }
    public string CurrencyCode { get; private set; } = "ETB";
    public decimal FtePercentage { get; private set; } = 100m;
    public ContractStatus Status { get; private set; }
    public Guid OrganizationId { get; set; }

    private EmploymentContract() { }

    public static EmploymentContract Create(
        string contractNumber,
        Guid employeeId,
        DateTime startDate,
        decimal grossSalary,
        string currencyCode,
        decimal ftePercentage,
        Guid organizationId,
        DateTime? endDate = null,
        Guid? projectId = null,
        Guid? fundCodeId = null)
    {
        if (grossSalary <= 0)
            throw new ArgumentOutOfRangeException(nameof(grossSalary), "Gross salary must be positive.");
        if (ftePercentage <= 0 || ftePercentage > 100)
            throw new ArgumentOutOfRangeException(nameof(ftePercentage), "FTE percentage must be between 1 and 100.");
        if (endDate.HasValue && endDate.Value < startDate)
            throw new ArgumentException("End date cannot precede start date.", nameof(endDate));

        return new EmploymentContract
        {
            ContractNumber = contractNumber.Trim().ToUpperInvariant(),
            EmployeeId = employeeId,
            ProjectId = projectId,
            FundCodeId = fundCodeId,
            StartDate = DateTime.SpecifyKind(startDate, DateTimeKind.Utc),
            EndDate = endDate.HasValue ? DateTime.SpecifyKind(endDate.Value, DateTimeKind.Utc) : null,
            GrossSalary = grossSalary,
            CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "ETB" : currencyCode.Trim().ToUpperInvariant(),
            FtePercentage = ftePercentage,
            Status = ContractStatus.Draft,
            OrganizationId = organizationId
        };
    }

    public void Activate() => Status = ContractStatus.Active;
    public void Terminate() => Status = ContractStatus.Terminated;
}
