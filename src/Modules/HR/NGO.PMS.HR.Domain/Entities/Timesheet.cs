using NGO.PMS.HR.Domain.Enums;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.HR.Domain.Entities;

public class Timesheet : AuditableEntity
{
    public Guid EmployeeId { get; private set; }
    public int PeriodYear { get; private set; }
    public int PeriodMonth { get; private set; }
    public DateTime PeriodStart { get; private set; }
    public DateTime PeriodEnd { get; private set; }
    public decimal TotalHoursWorked { get; private set; }
    public TimesheetStatus Status { get; private set; }
    public DateTime? SubmittedAt { get; private set; }
    public Guid? ApprovedBy { get; private set; }
    public DateTime? ApprovedAt { get; private set; }
    public string? RejectionReason { get; private set; }
    public Guid OrganizationId { get; private set; }

    public List<TimesheetEntry> Entries { get; private set; } = new();

    private Timesheet() { }

    public static Timesheet Create(
        Guid employeeId,
        int periodYear,
        int periodMonth,
        DateTime periodStart,
        DateTime periodEnd,
        Guid organizationId)
    {
        return new Timesheet
        {
            Id = Guid.NewGuid(),
            EmployeeId = employeeId,
            PeriodYear = periodYear,
            PeriodMonth = periodMonth,
            PeriodStart = periodStart,
            PeriodEnd = periodEnd,
            TotalHoursWorked = 0,
            Status = TimesheetStatus.Draft,
            OrganizationId = organizationId
        };
    }

    public void AddEntry(TimesheetEntry entry)
    {
        if (Status != TimesheetStatus.Draft)
            throw new InvalidOperationException("Cannot modify a submitted timesheet.");

        Entries.Add(entry);
        RecalculateTotalHours();
    }

    public void RecalculateTotalHours()
    {
        TotalHoursWorked = Entries.Sum(e => e.Hours);
    }

    public void Submit()
    {
        if (Status != TimesheetStatus.Draft)
            throw new InvalidOperationException("Only draft timesheets can be submitted.");

        if (TotalHoursWorked == 0)
            throw new InvalidOperationException("Cannot submit timesheet with zero hours.");

        Status = TimesheetStatus.Submitted;
        SubmittedAt = DateTime.UtcNow;
    }

    public void Approve(Guid approverId)
    {
        if (Status != TimesheetStatus.Submitted)
            throw new InvalidOperationException("Only submitted timesheets can be approved.");

        Status = TimesheetStatus.Approved;
        ApprovedBy = approverId;
        ApprovedAt = DateTime.UtcNow;
    }

    public void Reject(string reason)
    {
        if (Status != TimesheetStatus.Submitted)
            throw new InvalidOperationException("Only submitted timesheets can be rejected.");

        Status = TimesheetStatus.Rejected;
        RejectionReason = reason;
    }

    public Dictionary<Guid, decimal> GetEffortAllocationPercentages()
    {
        var allocation = new Dictionary<Guid, decimal>();

        foreach (var entry in Entries.Where(e => e.ProjectId.HasValue && !e.IsLeaveHours))
        {
            var projectId = entry.ProjectId!.Value;
            var percentage = (entry.Hours / TotalHoursWorked) * 100;

            if (allocation.ContainsKey(projectId))
                allocation[projectId] += percentage;
            else
                allocation[projectId] = percentage;
        }

        return allocation;
    }
}

public class TimesheetEntry : BaseEntity
{
    public Guid TimesheetId { get; private set; }
    public DateTime WorkDate { get; private set; }
    public Guid? ProjectId { get; private set; }
    public Guid? FundCodeId { get; private set; }
    public Guid? ActivityId { get; private set; }
    public decimal Hours { get; private set; }
    public bool IsLeaveHours { get; private set; }
    public string? Notes { get; private set; }

    private TimesheetEntry() { }

    public static TimesheetEntry Create(
        Guid timesheetId,
        DateTime workDate,
        decimal hours,
        Guid? projectId = null,
        Guid? fundCodeId = null,
        Guid? activityId = null,
        bool isLeaveHours = false,
        string? notes = null)
    {
        return new TimesheetEntry
        {
            Id = Guid.NewGuid(),
            TimesheetId = timesheetId,
            WorkDate = workDate,
            ProjectId = projectId,
            FundCodeId = fundCodeId,
            ActivityId = activityId,
            Hours = hours,
            IsLeaveHours = isLeaveHours,
            Notes = notes
        };
    }
}
