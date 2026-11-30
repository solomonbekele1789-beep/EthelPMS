using NGO.PMS.HR.Domain.Enums;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.HR.Domain.Entities;

public class AttendanceRecord : AuditableEntity
{
    public Guid EmployeeId { get; private set; }
    public DateTime WorkDate { get; private set; }
    public TimeSpan? CheckInTime { get; private set; }
    public TimeSpan? CheckOutTime { get; private set; }
    public decimal WorkedHours { get; private set; }
    public decimal OvertimeHours { get; private set; }
    public AttendanceStatus Status { get; private set; }
    public Guid? OfficeId { get; private set; }
    public string? Notes { get; private set; }
    public Guid OrganizationId { get; private set; }

    private AttendanceRecord() { }

    public static AttendanceRecord Create(
        Guid employeeId,
        DateTime workDate,
        AttendanceStatus status,
        Guid organizationId,
        TimeSpan? checkInTime = null,
        TimeSpan? checkOutTime = null,
        Guid? officeId = null,
        string? notes = null)
    {
        var record = new AttendanceRecord
        {
            Id = Guid.NewGuid(),
            EmployeeId = employeeId,
            WorkDate = workDate.Date,
            Status = status,
            CheckInTime = checkInTime,
            CheckOutTime = checkOutTime,
            OfficeId = officeId,
            Notes = notes,
            OrganizationId = organizationId
        };

        if (checkInTime.HasValue && checkOutTime.HasValue)
        {
            record.CalculateWorkedHours(checkInTime.Value, checkOutTime.Value);
        }

        return record;
    }

    public void CheckIn(TimeSpan time, Guid? officeId = null)
    {
        CheckInTime = time;
        OfficeId = officeId;
        Status = AttendanceStatus.Present;
    }

    public void CheckOut(TimeSpan time)
    {
        if (!CheckInTime.HasValue)
            throw new InvalidOperationException("Cannot check out without checking in first.");

        CheckOutTime = time;
        CalculateWorkedHours(CheckInTime.Value, time);
    }

    private void CalculateWorkedHours(TimeSpan checkIn, TimeSpan checkOut)
    {
        var totalMinutes = (checkOut - checkIn).TotalMinutes;

        if (totalMinutes < 0)
            totalMinutes += 24 * 60; // Handle overnight shifts

        var standardHours = 8m;
        WorkedHours = (decimal)(totalMinutes / 60);

        if (WorkedHours > standardHours)
        {
            OvertimeHours = WorkedHours - standardHours;
        }
    }

    public void MarkAsLeave()
    {
        Status = AttendanceStatus.OnLeave;
        WorkedHours = 0;
        OvertimeHours = 0;
    }

    public void MarkAsAbsent()
    {
        Status = AttendanceStatus.Absent;
        WorkedHours = 0;
        OvertimeHours = 0;
    }

    public void MarkAsHoliday()
    {
        Status = AttendanceStatus.Holiday;
        WorkedHours = 0;
        OvertimeHours = 0;
    }
}
