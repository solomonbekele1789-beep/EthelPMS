using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Assets.Domain.Entities;

public class Warehouse : AuditableEntity, ISoftDeletable
{
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? LocationAddress { get; private set; }
    public Guid? OfficeId { get; private set; }
    public Guid? ManagerUserId { get; private set; }
    public bool IsActive { get; private set; }
    public Guid OrganizationId { get; private set; }
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    private Warehouse() { }

    public static Warehouse Create(
        string code,
        string name,
        Guid organizationId,
        string? locationAddress = null,
        Guid? officeId = null,
        Guid? managerUserId = null)
    {
        return new Warehouse
        {
            Id = Guid.NewGuid(),
            Code = code,
            Name = name,
            LocationAddress = locationAddress,
            OfficeId = officeId,
            ManagerUserId = managerUserId,
            IsActive = true,
            OrganizationId = organizationId
        };
    }

    public void Update(string name, string? locationAddress, Guid? managerUserId)
    {
        Name = name;
        LocationAddress = locationAddress;
        ManagerUserId = managerUserId;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    public void Activate()
    {
        IsActive = true;
    }
}
