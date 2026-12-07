using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NGO.PMS.SharedKernel.Authorization;
using NGO.PMS.Governance.Application.Commands;

namespace NGO.PMS.Governance.API.Controllers;

[ApiController]
[Route("api/v1/governance/meetings/{meetingId:guid}/action-items")]
[Authorize]
[RequireModule("governance")]
public class ActionItemsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ActionItemsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<ActionResult<List<ActionItemDto>>> ListActionItems(Guid meetingId)
    {
        var result = await _mediator.Send(new ListActionItemsQuery(meetingId));
        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> CreateActionItem(
        Guid meetingId,
        [FromBody] CreateActionItemCommand command)
    {
        var canonicalized = command with { GovernanceMeetingId = meetingId };
        var id = await _mediator.Send(canonicalized);
        return CreatedAtAction(nameof(CreateActionItem), new { meetingId, id }, id);
    }

    [HttpPost("{id:guid}/complete")]
    public async Task<IActionResult> CompleteActionItem(Guid meetingId, Guid id)
    {
        await _mediator.Send(new CompleteActionItemCommand(id));
        return NoContent();
    }
}
