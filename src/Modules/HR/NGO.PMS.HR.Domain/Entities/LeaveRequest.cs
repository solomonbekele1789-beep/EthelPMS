using NGO.PMS.HR.Domain.Enums;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.HR.Domain.Entities;

public class LeaveRequest : AuditableEntity
{
    public Guid EmployeeId { get; private set; }
    public LeaveType LeaveType { get; private set; }
    public DateTime StartDate { get; private set; }
    public DateTime EndDate { get; private set; }
    public decimal TotalDays { get; private set; }
    public string? Reason { get; private set; }
    public LeaveRequestStatus Status { get; private set; }
    public Guid? ApprovedBy { get; private set; }
    public DateTime? ApprovedAt { get; private set; }
    public string? RejectionReason { get; private set; }
    public Guid OrganizationId { get; set; }

    private LeaveRequest() { }

    public static LeaveRequest Create(
        Guid employeeId,
        LeaveType leaveType,
        DateTime startDate,
        DateTime endDate,
        Guid organizationId,
        string? reason = null)
    {
        if (endDate.Date < startDate.Date)
            throw new ArgumentException("Leave end date cannot precede start date.", nameof(endDate));

        var totalDays = (decimal)((endDate.Date - startDate.Date).TotalDays + 1);
        return new LeaveRequest
        {
            EmployeeId = employeeId,
            LeaveType = leaveType,
            StartDate = DateTime.SpecifyKind(startDate.Date, DateTimeKind.Utc),
            EndDate = DateTime.SpecifyKind(endDate.Date, DateTimeKind.Utc),
            TotalDays = totalDays,
            Reason = reason?.Trim(),
            Status = LeaveRequestStatus.Pending,
            OrganizationId = organizationId
        };
    }

    public void Approve(Guid approverUserId)
    {
        if (Status != LeaveRequestStatus.Pending)
            throw new InvalidOperationException("Only pending leave requests can be approved.");
        Status = LeaveRequestStatus.Approved;
        ApprovedBy = approverUserId;
        ApprovedAt = DateTime.UtcNow;
    }

    public void Reject(Guid approverUserId, string? reason = null)
    {
        if (Status != LeaveRequestStatus.Pending)
            throw new InvalidOperationException("Only pending leave requests can be rejected.");
        Status = LeaveRequestStatus.Rejected;
        ApprovedBy = approverUserId;
        ApprovedAt = DateTime.UtcNow;
        RejectionReason = reason?.Trim();
    }
}
