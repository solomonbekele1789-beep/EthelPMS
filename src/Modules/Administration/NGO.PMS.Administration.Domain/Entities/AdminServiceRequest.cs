using NGO.PMS.Administration.Domain.Enums;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Administration.Domain.Entities;

public class AdminServiceRequest : AuditableEntity
{
    public string RequestNumber { get; private set; } = null!;
    public AdminRequestCategory Category { get; private set; }
    public AdminRequestPriority Priority { get; private set; }
    public string Subject { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public Guid RequestedByUserId { get; private set; }
    public Guid? FacilityId { get; private set; }
    public DateTime? NeededByDate { get; private set; }
    public AdminRequestStatus Status { get; private set; }
    public Guid? ApprovedBy { get; private set; }
    public DateTime? CompletedAt { get; private set; }
    public string? ResolutionNotes { get; private set; }
    public Guid OrganizationId { get; set; }

    private AdminServiceRequest() { }

    public static AdminServiceRequest Create(
        string requestNumber,
        AdminRequestCategory category,
        AdminRequestPriority priority,
        string subject,
        string description,
        Guid requestedByUserId,
        Guid organizationId,
        Guid? facilityId = null,
        DateTime? neededByDate = null)
    {
        return new AdminServiceRequest
        {
            RequestNumber = requestNumber.Trim().ToUpperInvariant(),
            Category = category,
            Priority = priority,
            Subject = subject.Trim(),
            Description = description.Trim(),
            RequestedByUserId = requestedByUserId,
            FacilityId = facilityId,
            NeededByDate = neededByDate.HasValue ? DateTime.SpecifyKind(neededByDate.Value, DateTimeKind.Utc) : null,
            Status = AdminRequestStatus.Submitted,
            OrganizationId = organizationId
        };
    }

    public void Approve(Guid approverUserId)
    {
        if (Status != AdminRequestStatus.Submitted)
            throw new InvalidOperationException("Only submitted requests can be approved.");
        Status = AdminRequestStatus.Approved;
        ApprovedBy = approverUserId;
    }

    public void Complete(string? resolutionNotes = null)
    {
        if (Status is AdminRequestStatus.Completed or AdminRequestStatus.Rejected)
            throw new InvalidOperationException("Request is already closed.");
        Status = AdminRequestStatus.Completed;
        CompletedAt = DateTime.UtcNow;
        ResolutionNotes = resolutionNotes?.Trim();
    }

    public void Reject(string? notes = null)
    {
        if (Status == AdminRequestStatus.Completed)
            throw new InvalidOperationException("Completed requests cannot be rejected.");
        Status = AdminRequestStatus.Rejected;
        ResolutionNotes = notes?.Trim();
    }
}
