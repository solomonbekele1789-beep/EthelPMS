using NGO.PMS.HR.Domain.Enums;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.HR.Domain.Entities;

public class Employee : AuditableEntity
{
    public string EmployeeNumber { get; private set; } = null!;
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string? Phone { get; private set; }
    public Guid DepartmentId { get; private set; }
    public Guid PositionId { get; private set; }
    public Guid? OfficeId { get; private set; }
    public Guid? ManagerEmployeeId { get; private set; }
    public Guid? UserId { get; private set; }
    public EmploymentType EmploymentType { get; private set; }
    public EmploymentStatus Status { get; private set; }
    public DateTime HireDate { get; private set; }
    public DateTime? TerminationDate { get; private set; }
    public string? NationalIdOrTin { get; private set; }
    public Guid OrganizationId { get; set; }

    public string FullName => $"{FirstName} {LastName}".Trim();

    private Employee() { }

    public static Employee Create(
        string employeeNumber,
        string firstName,
        string lastName,
        string email,
        Guid departmentId,
        Guid positionId,
        EmploymentType employmentType,
        DateTime hireDate,
        Guid organizationId,
        string? phone = null,
        Guid? officeId = null,
        Guid? managerEmployeeId = null,
        Guid? userId = null,
        string? nationalIdOrTin = null)
    {
        return new Employee
        {
            EmployeeNumber = employeeNumber.Trim().ToUpperInvariant(),
            FirstName = firstName.Trim(),
            LastName = lastName.Trim(),
            Email = email.Trim(),
            Phone = phone?.Trim(),
            DepartmentId = departmentId,
            PositionId = positionId,
            OfficeId = officeId,
            ManagerEmployeeId = managerEmployeeId,
            UserId = userId,
            EmploymentType = employmentType,
            Status = EmploymentStatus.Active,
            HireDate = DateTime.SpecifyKind(hireDate, DateTimeKind.Utc),
            NationalIdOrTin = nationalIdOrTin?.Trim(),
            OrganizationId = organizationId
        };
    }

    public void Terminate(DateTime terminationDate)
    {
        if (Status == EmploymentStatus.Terminated)
            throw new InvalidOperationException("Employee is already terminated.");
        Status = EmploymentStatus.Terminated;
        TerminationDate = DateTime.SpecifyKind(terminationDate, DateTimeKind.Utc);
    }
}
