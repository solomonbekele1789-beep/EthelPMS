using NGO.PMS.FieldOps.Domain.Enums;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.FieldOps.Domain.Entities;

public class FieldVisit : AuditableEntity
{
    public string VisitNumber { get; private set; } = string.Empty;
    public Guid ProjectId { get; private set; }
    public Guid? InterventionAreaId { get; private set; }
    public Guid? OfficeId { get; private set; }
    public Guid LeadUserId { get; private set; }
    public DateTime PlannedDate { get; private set; }
    public DateTime? ActualDate { get; private set; }
    public string CommunityOrSiteName { get; private set; } = string.Empty;
    public string Purpose { get; private set; } = string.Empty;
    public FieldVisitStatus Status { get; private set; }
    public decimal? Latitude { get; private set; }
    public decimal? Longitude { get; private set; }
    public Guid OrganizationId { get; private set; }

    public List<FieldVisitChecklistItem> ChecklistItems { get; private set; } = new();

    private FieldVisit() { }

    public static FieldVisit Create(
        string visitNumber,
        Guid projectId,
        Guid leadUserId,
        DateTime plannedDate,
        string communityOrSiteName,
        string purpose,
        Guid organizationId,
        Guid? interventionAreaId = null,
        Guid? officeId = null,
        decimal? latitude = null,
        decimal? longitude = null)
    {
        return new FieldVisit
        {
            Id = Guid.NewGuid(),
            VisitNumber = visitNumber,
            ProjectId = projectId,
            InterventionAreaId = interventionAreaId,
            OfficeId = officeId,
            LeadUserId = leadUserId,
            PlannedDate = plannedDate,
            CommunityOrSiteName = communityOrSiteName,
            Purpose = purpose,
            Status = FieldVisitStatus.Planned,
            Latitude = latitude,
            Longitude = longitude,
            OrganizationId = organizationId
        };
    }

    public void Start(DateTime actualDate)
    {
        if (Status != FieldVisitStatus.Planned)
            throw new InvalidOperationException("Only planned visits can be started.");

        Status = FieldVisitStatus.InProgress;
        ActualDate = actualDate;
    }

    public void Complete()
    {
        if (Status != FieldVisitStatus.InProgress)
            throw new InvalidOperationException("Only in-progress visits can be completed.");

        Status = FieldVisitStatus.Completed;
    }

    public void Cancel()
    {
        if (Status == FieldVisitStatus.Completed)
            throw new InvalidOperationException("Cannot cancel completed visits.");

        Status = FieldVisitStatus.Cancelled;
    }

    public void AddChecklistItem(FieldVisitChecklistItem item)
    {
        ChecklistItems.Add(item);
    }

    public void SetLocation(decimal latitude, decimal longitude)
    {
        Latitude = latitude;
        Longitude = longitude;
    }
}

public class FieldVisitChecklistItem : BaseEntity
{
    public Guid FieldVisitId { get; private set; }
    public string Category { get; private set; } = string.Empty;
    public string Question { get; private set; } = string.Empty;
    public string? ResponseValue { get; private set; }
    public bool IsCompliant { get; private set; }
    public string? Remarks { get; private set; }

    private FieldVisitChecklistItem() { }

    public static FieldVisitChecklistItem Create(
        Guid fieldVisitId,
        string category,
        string question,
        string? responseValue = null,
        bool isCompliant = false,
        string? remarks = null)
    {
        return new FieldVisitChecklistItem
        {
            Id = Guid.NewGuid(),
            FieldVisitId = fieldVisitId,
            Category = category,
            Question = question,
            ResponseValue = responseValue,
            IsCompliant = isCompliant,
            Remarks = remarks
        };
    }

    public void UpdateResponse(string responseValue, bool isCompliant, string? remarks = null)
    {
        ResponseValue = responseValue;
        IsCompliant = isCompliant;
        Remarks = remarks;
    }
}
