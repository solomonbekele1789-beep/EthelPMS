using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.HR.Domain.Entities;

public class Position : AuditableEntity
{
    public string Code { get; private set; } = null!;
    public string Title { get; private set; } = null!;
    public Guid DepartmentId { get; private set; }
    public string? GradeLevel { get; private set; }
    public decimal? MinSalary { get; private set; }
    public decimal? MaxSalary { get; private set; }
    public string CurrencyCode { get; private set; } = "ETB";
    public bool IsActive { get; private set; }
    public Guid OrganizationId { get; set; }

    private Position() { }

    public static Position Create(
        string code,
        string title,
        Guid departmentId,
        Guid organizationId,
        string? gradeLevel = null,
        decimal? minSalary = null,
        decimal? maxSalary = null,
        string currencyCode = "ETB")
    {
        if (minSalary.HasValue && maxSalary.HasValue && maxSalary.Value < minSalary.Value)
            throw new ArgumentException("Max salary cannot be less than min salary.", nameof(maxSalary));

        return new Position
        {
            Code = code.Trim().ToUpperInvariant(),
            Title = title.Trim(),
            DepartmentId = departmentId,
            GradeLevel = gradeLevel?.Trim(),
            MinSalary = minSalary,
            MaxSalary = maxSalary,
            CurrencyCode = string.IsNullOrWhiteSpace(currencyCode) ? "ETB" : currencyCode.Trim().ToUpperInvariant(),
            IsActive = true,
            OrganizationId = organizationId
        };
    }

    public void Deactivate() => IsActive = false;
}
