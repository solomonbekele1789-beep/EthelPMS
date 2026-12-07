using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NGO.PMS.SharedKernel.Authorization;
using NGO.PMS.HR.Application.Commands.Timesheets;
using NGO.PMS.HR.Application.DTOs;
using NGO.PMS.HR.Application.Queries;
using NGO.PMS.HR.Domain.Enums;

namespace NGO.PMS.HR.API.Controllers;

[ApiController]
[Route("api/v1/hr/timesheets")]
[Authorize]
[RequireModule("hr")]
public class TimesheetsController : ControllerBase
{
    private readonly IMediator _mediator;

    public TimesheetsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<ActionResult<List<TimesheetDto>>> GetTimesheets(
        [FromQuery] Guid? employeeId = null,
        [FromQuery] int? year = null,
        [FromQuery] int? month = null,
        [FromQuery] TimesheetStatus? status = null)
    {
        var query = new GetTimesheetsQuery(employeeId, year, month, status);
        var result = await _mediator.Send(query);
        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> CreateTimesheet([FromBody] CreateTimesheetCommand command)
    {
        var id = await _mediator.Send(command);
        return CreatedAtAction(nameof(GetTimesheets), new { id }, id);
    }

    [HttpPost("{id}/submit")]
    public async Task<IActionResult> SubmitTimesheet(Guid id)
    {
        await _mediator.Send(new SubmitTimesheetCommand(id));
        return NoContent();
    }

    [HttpPost("{id}/approve")]
    public async Task<IActionResult> ApproveTimesheet(Guid id)
    {
        await _mediator.Send(new ApproveTimesheetCommand(id));
        return NoContent();
    }
}
