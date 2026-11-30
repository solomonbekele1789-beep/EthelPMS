using Microsoft.EntityFrameworkCore;
using NGO.PMS.HR.Domain.Entities;
using NGO.PMS.SharedKernel.Outbox;

namespace NGO.PMS.HR.Application.Abstractions;

public interface IHrDbContext
{
    DbSet<Department> Departments { get; }
    DbSet<Position> Positions { get; }
    DbSet<Employee> Employees { get; }
    DbSet<EmploymentContract> EmploymentContracts { get; }
    DbSet<LeaveRequest> LeaveRequests { get; }
    DbSet<Timesheet> Timesheets { get; }
    DbSet<TimesheetEntry> TimesheetEntries { get; }
    DbSet<AttendanceRecord> AttendanceRecords { get; }
    DbSet<PublicHoliday> PublicHolidays { get; }
    DbSet<OutboxMessage> OutboxMessages { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
