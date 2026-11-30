using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.HR.Application.Abstractions;
using NGO.PMS.HR.Application.DTOs;
using NGO.PMS.HR.Domain.Enums;

namespace NGO.PMS.HR.Application.Queries;

public record GetPayrollAllocationExportQuery(int Year, int Month) : IRequest<List<PayrollAllocationExportDto>>;

public class GetPayrollAllocationExportQueryHandler : IRequestHandler<GetPayrollAllocationExportQuery, List<PayrollAllocationExportDto>>
{
    private readonly IHrDbContext _db;

    public GetPayrollAllocationExportQueryHandler(IHrDbContext db)
    {
        _db = db;
    }

    public async Task<List<PayrollAllocationExportDto>> Handle(GetPayrollAllocationExportQuery request, CancellationToken cancellationToken)
    {
        var timesheets = await _db.Timesheets
            .Include(t => t.Entries)
            .Where(t => t.PeriodYear == request.Year
                     && t.PeriodMonth == request.Month
                     && t.Status == TimesheetStatus.Approved)
            .ToListAsync(cancellationToken);

        var employeeIds = timesheets.Select(t => t.EmployeeId).Distinct().ToList();

        var employees = await _db.Employees
            .Where(e => employeeIds.Contains(e.Id))
            .ToListAsync(cancellationToken);

        var contracts = await _db.EmploymentContracts
            .Where(c => employeeIds.Contains(c.EmployeeId)
                     && c.Status == Domain.Enums.ContractStatus.Active)
            .ToListAsync(cancellationToken);

        var result = new List<PayrollAllocationExportDto>();

        foreach (var timesheet in timesheets)
        {
            var employee = employees.FirstOrDefault(e => e.Id == timesheet.EmployeeId);
            var contract = contracts.FirstOrDefault(c => c.EmployeeId == timesheet.EmployeeId);

            if (employee == null || contract == null)
                continue;

            var allocations = timesheet.GetEffortAllocationPercentages();

            foreach (var allocation in allocations)
            {
                var projectId = allocation.Key;
                var percentage = allocation.Value;

                var entry = timesheet.Entries
                    .FirstOrDefault(e => e.ProjectId == projectId && !e.IsLeaveHours);

                result.Add(new PayrollAllocationExportDto
                {
                    EmployeeCode = employee.EmployeeNumber,
                    EmployeeName = $"{employee.FirstName} {employee.LastName}",
                    // Cross-module note: HR cannot reference Projects.DbContext directly.
                    // To show project codes in exports, two options:
                    //   (a) Add an IProjectCodeLookup abstraction to HR.Application.Abstractions,
                    //       implement it in HR.Infrastructure using Dapper against the projects schema.
                    //   (b) Subscribe to ProjectCreatedIntegrationEvent and cache project codes in HR.
                    // For now, the UUID is used. Update when a cross-module lookup strategy is agreed.
                    ProjectCode = projectId.ToString(),
                    FundCode = entry?.FundCodeId?.ToString(),
                    EffortPercentage = percentage,
                    MonthlySalary = contract.GrossSalary,
                    AllocatedAmount = contract.GrossSalary * (percentage / 100),
                    Year = request.Year,
                    Month = request.Month
                });
            }
        }

        return result.OrderBy(r => r.EmployeeCode).ThenBy(r => r.ProjectCode).ToList();
    }
}
