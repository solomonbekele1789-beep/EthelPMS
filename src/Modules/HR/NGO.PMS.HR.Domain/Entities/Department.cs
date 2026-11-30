using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.HR.Domain.Entities;

public class Department : AuditableEntity
{
    public string Code { get; private set; } = null!;
    public string Name { get; private set; } = null!;
    public Guid? ParentDepartmentId { get; private set; }
    public Guid? OfficeId { get; private set; }
    public Guid? HeadEmployeeId { get; private set; }
    public string? Description { get; private set; }
    public bool IsActive { get; private set; }
    public Guid OrganizationId { get; set; }

    private Department() { }

    public static Department Create(
        string code,
        string name,
        Guid organizationId,
        Guid? parentDepartmentId = null,
        Guid? officeId = null,
        string? description = null)
    {
        return new Department
        {
            Code = code.Trim().ToUpperInvariant(),
            Name = name.Trim(),
            ParentDepartmentId = parentDepartmentId,
            OfficeId = officeId,
            Description = description?.Trim(),
            IsActive = true,
            OrganizationId = organizationId
        };
    }

    public void AssignHead(Guid employeeId) => HeadEmployeeId = employeeId;
    public void Deactivate() => IsActive = false;
}
