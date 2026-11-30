using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.HR.Domain.Entities;

public class PublicHoliday : AuditableEntity
{
    public string Name { get; private set; } = string.Empty;
    public DateTime HolidayDate { get; private set; }
    public bool IsRecurring { get; private set; }
    public string? Description { get; private set; }
    public Guid OrganizationId { get; private set; }

    private PublicHoliday() { }

    public static PublicHoliday Create(
        string name,
        DateTime holidayDate,
        bool isRecurring,
        Guid organizationId,
        string? description = null)
    {
        return new PublicHoliday
        {
            Id = Guid.NewGuid(),
            Name = name,
            HolidayDate = holidayDate.Date,
            IsRecurring = isRecurring,
            Description = description,
            OrganizationId = organizationId
        };
    }

    public void Update(string name, DateTime holidayDate, bool isRecurring, string? description)
    {
        Name = name;
        HolidayDate = holidayDate.Date;
        IsRecurring = isRecurring;
        Description = description;
    }
}
