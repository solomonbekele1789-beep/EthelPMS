using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NGO.PMS.SharedKernel.Authorization;
using NGO.PMS.Projects.Application.Commands;

namespace NGO.PMS.Projects.API.Controllers;

[ApiController]
[Route("api/v1/programmes")]
[Authorize]
[RequireModule("projects")]
public class ProgrammesController : ControllerBase
{
    private readonly IMediator _mediator;

    public ProgrammesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> CreateProgramme([FromBody] CreateProgrammeCommand command)
    {
        var id = await _mediator.Send(command);
        return CreatedAtAction(nameof(CreateProgramme), new { id }, id);
    }
}
