using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NGO.PMS.SharedKernel.Authorization;
using NGO.PMS.HR.Application.Commands.Attendance;

namespace NGO.PMS.HR.API.Controllers;

[ApiController]
[Route("api/v1/hr/attendance")]
[Authorize]
[RequireModule("hr")]
public class AttendanceController : ControllerBase
{
    private readonly IMediator _mediator;

    public AttendanceController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> RecordAttendance([FromBody] RecordAttendanceCommand command)
    {
        var id = await _mediator.Send(command);
        return CreatedAtAction(nameof(RecordAttendance), new { id }, id);
    }
}
