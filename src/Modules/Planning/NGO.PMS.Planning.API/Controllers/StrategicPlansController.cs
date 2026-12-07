using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NGO.PMS.SharedKernel.Authorization;
using NGO.PMS.Planning.Application.Commands;

namespace NGO.PMS.Planning.API.Controllers;

[ApiController]
[Route("api/v1/planning/strategic-plans")]
[Authorize]
[RequireModule("planning")]
public class StrategicPlansController : ControllerBase
{
    private readonly IMediator _mediator;

    public StrategicPlansController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> CreateStrategicPlan([FromBody] CreateStrategicPlanCommand command)
    {
        var id = await _mediator.Send(command);
        return CreatedAtAction(nameof(CreateStrategicPlan), new { id }, id);
    }
}
