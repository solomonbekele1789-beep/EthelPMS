using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Governance.Domain.Entities;

public class ActionItem : AuditableEntity
{
    public Guid GovernanceMeetingId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public Guid? AssignedToUserId { get; private set; }
    public DateTime? DueDate { get; private set; }
    public bool IsCompleted { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public Guid OrganizationId { get; private set; }

    private ActionItem() { }

    public static ActionItem Create(
        Guid governanceMeetingId,
        string title,
        Guid organizationId,
        string? description = null,
        Guid? assignedToUserId = null,
        DateTime? dueDate = null)
    {
        return new ActionItem
        {
            Id = Guid.NewGuid(),
            GovernanceMeetingId = governanceMeetingId,
            Title = title,
            Description = description,
            AssignedToUserId = assignedToUserId,
            DueDate = dueDate,
            IsCompleted = false,
            OrganizationId = organizationId
        };
    }

    public void Update(string title, string? description, Guid? assignedToUserId, DateTime? dueDate)
    {
        Title = title;
        Description = description;
        AssignedToUserId = assignedToUserId;
        DueDate = dueDate;
    }

    public void MarkAsCompleted()
    {
        IsCompleted = true;
        CompletedAt = DateTime.UtcNow;
    }

    public void Reopen()
    {
        IsCompleted = false;
        CompletedAt = null;
    }

    public bool IsOverdue()
    {
        return !IsCompleted && DueDate.HasValue && DueDate.Value < DateTime.UtcNow;
    }
}
