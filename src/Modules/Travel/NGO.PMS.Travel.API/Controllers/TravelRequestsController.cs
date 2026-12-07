using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NGO.PMS.SharedKernel.Authorization;
using NGO.PMS.Travel.Application.DTOs;
using NGO.PMS.Travel.Application.Features.TravelRequests.Commands;
using NGO.PMS.Travel.Application.Features.TravelRequests.Queries;
using NGO.PMS.Travel.Domain.Enums;

namespace NGO.PMS.Travel.API.Controllers;

[ApiController]
[Route("api/v1/travel/requests")]
[Authorize]
[RequireModule("travel")]
public class TravelRequestsController : ControllerBase
{
    private readonly IMediator _mediator;

    public TravelRequestsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<ActionResult<List<TravelRequestDto>>> GetTravelRequests(
        [FromQuery] TravelRequestStatus? status = null,
        [FromQuery] Guid? employeeId = null,
        [FromQuery] Guid? projectId = null)
    {
        var query = new GetTravelRequestsQuery(status, employeeId, projectId);
        var result = await _mediator.Send(query);
        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<TravelRequestDto>> CreateTravelRequest([FromBody] CreateTravelRequestCommand command)
    {
        var result = await _mediator.Send(command);
        return CreatedAtAction(nameof(GetTravelRequests), new { id = result.Id }, result);
    }

    [HttpPost("{id}/submit")]
    public async Task<ActionResult<TravelRequestDto>> SubmitTravelRequest(Guid id)
    {
        var command = new SubmitTravelRequestCommand(id);
        var result = await _mediator.Send(command);
        return Ok(result);
    }

    [HttpPost("{id}/approve")]
    public async Task<ActionResult<TravelRequestDto>> ApproveTravelRequest(Guid id, [FromBody] Guid approverId)
    {
        var command = new ApproveTravelRequestCommand(id, approverId);
        var result = await _mediator.Send(command);
        return Ok(result);
    }
}
