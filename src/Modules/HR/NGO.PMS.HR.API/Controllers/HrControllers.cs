using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NGO.PMS.HR.Application.Commands;
using NGO.PMS.HR.Application.Queries;
using NGO.PMS.HR.Domain.Enums;
using NGO.PMS.SharedKernel.Authorization;

namespace NGO.PMS.HR.API.Controllers;

[ApiController]
[Route("api/v1/hr")]
[Authorize]
public class HrOrganizationController : ControllerBase
{
    private readonly ISender _sender;
    public HrOrganizationController(ISender sender) => _sender = sender;

    [HttpGet("summary")]
    [RequirePermission("hr.employees.read")]
    public async Task<IActionResult> Summary() => Ok(await _sender.Send(new GetHrSummaryQuery()));

    [HttpGet("departments")]
    [RequirePermission("hr.departments.read")]
    public async Task<IActionResult> ListDepartments() => Ok(await _sender.Send(new ListDepartmentsQuery()));

    [HttpPost("departments")]
    [RequirePermission("hr.departments.create")]
    public async Task<IActionResult> CreateDepartment(CreateDepartmentCommand command)
    {
        var id = await _sender.Send(command);
        return Created($"api/v1/hr/departments/{id}", new { id });
    }

    [HttpGet("positions")]
    [RequirePermission("hr.departments.read")]
    public async Task<IActionResult> ListPositions([FromQuery] Guid? departmentId = null)
        => Ok(await _sender.Send(new ListPositionsQuery(departmentId)));

    [HttpPost("positions")]
    [RequirePermission("hr.departments.create")]
    public async Task<IActionResult> CreatePosition(CreatePositionCommand command)
    {
        var id = await _sender.Send(command);
        return Created($"api/v1/hr/positions/{id}", new { id });
    }
}

[ApiController]
[Route("api/v1/hr/employees")]
[Authorize]
public class EmployeesController : ControllerBase
{
    private readonly ISender _sender;
    public EmployeesController(ISender sender) => _sender = sender;

    [HttpGet]
    [RequirePermission("hr.employees.read")]
    public async Task<IActionResult> List([FromQuery] Guid? departmentId = null, [FromQuery] EmploymentStatus? status = null)
        => Ok(await _sender.Send(new ListEmployeesQuery(departmentId, status)));

    [HttpPost]
    [RequirePermission("hr.employees.create")]
    public async Task<IActionResult> Create(CreateEmployeeCommand command)
    {
        var id = await _sender.Send(command);
        return Created($"api/v1/hr/employees/{id}", new { id });
    }

    [HttpPost("{id:guid}/terminate")]
    [RequirePermission("hr.employees.update")]
    public async Task<IActionResult> Terminate(Guid id, [FromBody] TerminateEmployeeCommand command)
    {
        if (id != command.EmployeeId) return BadRequest();
        await _sender.Send(command);
        return NoContent();
    }
}

[ApiController]
[Route("api/v1/hr/contracts")]
[Authorize]
public class EmploymentContractsController : ControllerBase
{
    private readonly ISender _sender;
    public EmploymentContractsController(ISender sender) => _sender = sender;

    [HttpGet]
    [RequirePermission("hr.contracts.read")]
    public async Task<IActionResult> List([FromQuery] Guid? employeeId = null)
        => Ok(await _sender.Send(new ListEmploymentContractsQuery(employeeId)));

    [HttpPost]
    [RequirePermission("hr.contracts.create")]
    public async Task<IActionResult> Create(CreateEmploymentContractCommand command)
    {
        var id = await _sender.Send(command);
        return Created($"api/v1/hr/contracts/{id}", new { id });
    }

    [HttpPost("{id:guid}/activate")]
    [RequirePermission("hr.contracts.update")]
    public async Task<IActionResult> Activate(Guid id)
    {
        await _sender.Send(new ActivateContractCommand(id));
        return NoContent();
    }
}

[ApiController]
[Route("api/v1/hr/leave-requests")]
[Authorize]
public class LeaveRequestsController : ControllerBase
{
    private readonly ISender _sender;
    public LeaveRequestsController(ISender sender) => _sender = sender;

    [HttpGet]
    [RequirePermission("hr.leave.read")]
    public async Task<IActionResult> List([FromQuery] LeaveRequestStatus? status = null)
        => Ok(await _sender.Send(new ListLeaveRequestsQuery(status)));

    [HttpPost]
    [RequirePermission("hr.leave.create")]
    public async Task<IActionResult> Submit(SubmitLeaveRequestCommand command)
    {
        var id = await _sender.Send(command);
        return Created($"api/v1/hr/leave-requests/{id}", new { id });
    }

    [HttpPost("{id:guid}/approve")]
    [RequirePermission("hr.leave.approve")]
    public async Task<IActionResult> Approve(Guid id)
    {
        await _sender.Send(new ApproveLeaveRequestCommand(id));
        return NoContent();
    }

    [HttpPost("{id:guid}/reject")]
    [RequirePermission("hr.leave.approve")]
    public async Task<IActionResult> Reject(Guid id, [FromBody] RejectLeaveRequestCommand command)
    {
        if (id != command.LeaveRequestId) return BadRequest();
        await _sender.Send(command);
        return NoContent();
    }
}
