using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NGO.PMS.SharedKernel.Authorization;
using NGO.PMS.FieldOps.Application.Commands;

namespace NGO.PMS.FieldOps.API.Controllers;

[ApiController]
[Route("api/v1/field-ops")]
[Authorize]
[RequireModule("fieldops")]
public class FieldOpsController : ControllerBase
{
    private readonly IMediator _mediator;

    public FieldOpsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost("visits")]
    public async Task<ActionResult<Guid>> CreateFieldVisit([FromBody] CreateFieldVisitCommand command)
    {
        var id = await _mediator.Send(command);
        return CreatedAtAction(nameof(CreateFieldVisit), new { id }, id);
    }

    [HttpPost("offline-sync/push")]
    public async Task<ActionResult<Guid>> ProcessOfflineSync([FromBody] ProcessOfflineSyncCommand command)
    {
        var id = await _mediator.Send(command);
        return Ok(new { syncBatchId = id, status = "applied" });
    }
}
