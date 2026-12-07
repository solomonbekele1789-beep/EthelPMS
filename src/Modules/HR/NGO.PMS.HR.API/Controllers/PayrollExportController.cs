using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NGO.PMS.SharedKernel.Authorization;
using NGO.PMS.HR.Application.DTOs;
using NGO.PMS.HR.Application.Queries;
using System.Text;

namespace NGO.PMS.HR.API.Controllers;

[ApiController]
[Route("api/v1/hr/payroll-allocation")]
[Authorize]
[RequireModule("hr")]
public class PayrollExportController : ControllerBase
{
    private readonly IMediator _mediator;

    public PayrollExportController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet("export/csv")]
    public async Task<IActionResult> ExportPayrollAllocationCsv([FromQuery] int year, [FromQuery] int month)
    {
        var query = new GetPayrollAllocationExportQuery(year, month);
        var data = await _mediator.Send(query);

        var csv = new StringBuilder();
        csv.AppendLine("Employee Code,Employee Name,Project Code,Fund Code,Effort %,Monthly Salary,Allocated Amount,Year,Month");

        foreach (var item in data)
        {
            csv.AppendLine($"{item.EmployeeCode},{item.EmployeeName},{item.ProjectCode},{item.FundCode ?? "N/A"},{item.EffortPercentage:F2},{item.MonthlySalary:F2},{item.AllocatedAmount:F2},{item.Year},{item.Month}");
        }

        var bytes = Encoding.UTF8.GetBytes(csv.ToString());
        return File(bytes, "text/csv", $"payroll_allocation_{year}_{month:00}.csv");
    }
}
