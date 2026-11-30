using NGO.PMS.HR.Domain.Enums;

namespace NGO.PMS.HR.Application.DTOs;

public record TimesheetDto
{
    public Guid Id { get; init; }
    public Guid EmployeeId { get; init; }
    public int PeriodYear { get; init; }
    public int PeriodMonth { get; init; }
    public DateTime PeriodStart { get; init; }
    public DateTime PeriodEnd { get; init; }
    public decimal TotalHoursWorked { get; init; }
    public TimesheetStatus Status { get; init; }
    public DateTime? SubmittedAt { get; init; }
    public Guid? ApprovedBy { get; init; }
    public DateTime? ApprovedAt { get; init; }
    public string? RejectionReason { get; init; }
    public List<TimesheetEntryDto> Entries { get; init; } = new();
}

public record TimesheetEntryDto
{
    public Guid Id { get; init; }
    public DateTime WorkDate { get; init; }
    public Guid? ProjectId { get; init; }
    public Guid? FundCodeId { get; init; }
    public Guid? ActivityId { get; init; }
    public decimal Hours { get; init; }
    public bool IsLeaveHours { get; init; }
    public string? Notes { get; init; }
}

public record AttendanceRecordDto
{
    public Guid Id { get; init; }
    public Guid EmployeeId { get; init; }
    public DateTime WorkDate { get; init; }
    public TimeSpan? CheckInTime { get; init; }
    public TimeSpan? CheckOutTime { get; init; }
    public decimal WorkedHours { get; init; }
    public decimal OvertimeHours { get; init; }
    public AttendanceStatus Status { get; init; }
    public Guid? OfficeId { get; init; }
    public string? Notes { get; init; }
}

public record PublicHolidayDto
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public DateTime HolidayDate { get; init; }
    public bool IsRecurring { get; init; }
    public string? Description { get; init; }
}

public record GrantEffortAllocationDto
{
    public Guid EmployeeId { get; init; }
    public string EmployeeName { get; init; } = string.Empty;
    public int Year { get; init; }
    public int Month { get; init; }
    public decimal MonthlySalary { get; init; }
    public List<ProjectAllocationDto> ProjectAllocations { get; init; } = new();
}

public record ProjectAllocationDto
{
    public Guid ProjectId { get; init; }
    public string ProjectCode { get; init; } = string.Empty;
    public Guid? FundCodeId { get; init; }
    public string? FundCode { get; init; }
    public decimal EffortPercentage { get; init; }
    public decimal AllocatedCost { get; init; }
}

public record PayrollAllocationExportDto
{
    public string EmployeeCode { get; init; } = string.Empty;
    public string EmployeeName { get; init; } = string.Empty;
    public string ProjectCode { get; init; } = string.Empty;
    public string? FundCode { get; init; }
    public decimal EffortPercentage { get; init; }
    public decimal MonthlySalary { get; init; }
    public decimal AllocatedAmount { get; init; }
    public int Year { get; init; }
    public int Month { get; init; }
}
