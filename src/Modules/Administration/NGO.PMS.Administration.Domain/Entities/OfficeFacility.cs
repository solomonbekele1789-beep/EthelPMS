using NGO.PMS.Administration.Domain.Enums;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Administration.Domain.Entities;

public class OfficeFacility : AuditableEntity
{
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public FacilityType FacilityType { get; private set; }
    public string Address { get; private set; } = null!;
    public Guid? OfficeId { get; private set; }
    public int Capacity { get; private set; }
    public decimal? MonthlyLeaseCost { get; private set; }
    public string CurrencyCode { get; private set; } = "ETB";
    public DateTime? LeaseEndDate { get; private set; }
    public bool IsActive { get; private set; }
    public Guid OrganizationId { get; set; }

    private OfficeFacility() { }

    public static OfficeFacility Create(
        string code,
        string name,
        FacilityType facilityType,
        string address,
        int capacity,
        Guid organizationId,
        decimal? monthlyLeaseCost = null,
        string currencyCode = "ETB",
        DateTime? leaseEndDate = null,
        Guid? officeId = null)
    {
        return new OfficeFacility
        {
            Code = code.Trim().ToUpperInvariant(),
            Name = name.Trim(),
            FacilityType = facilityType,
            Address = address.Trim(),
            Capacity = Math.Max(0, capacity),
            MonthlyLeaseCost = monthlyLeaseCost,
            CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "ETB" : currencyCode.Trim().ToUpperInvariant(),
            LeaseEndDate = leaseEndDate.HasValue ? DateTime.SpecifyKind(leaseEndDate.Value, DateTimeKind.Utc) : null,
            OfficeId = officeId,
            IsActive = true,
            OrganizationId = organizationId
        };
    }

    public void Deactivate() => IsActive = false;
}
