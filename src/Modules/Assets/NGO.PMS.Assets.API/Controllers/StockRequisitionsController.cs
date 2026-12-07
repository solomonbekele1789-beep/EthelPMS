using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NGO.PMS.SharedKernel.Authorization;
using NGO.PMS.Assets.Application.Commands.StockRequisitions.ApproveStockRequisition;
using NGO.PMS.Assets.Application.Commands.StockRequisitions.CreateStockRequisition;
using NGO.PMS.Assets.Application.Queries.ListStockRequisitions;
using NGO.PMS.Assets.Domain.Entities;

namespace NGO.PMS.Assets.API.Controllers;

[ApiController]
[Route("api/v1/assets/requisitions")]
[Authorize]
[RequireModule("assets")]
public class StockRequisitionsController : ControllerBase
{
    private readonly IMediator _mediator;

    public StockRequisitionsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<ActionResult<List<StockRequisitionDto>>> ListRequisitions(
        [FromQuery] Guid? warehouseId,
        [FromQuery] RequisitionStatus? status)
    {
        var result = await _mediator.Send(new ListStockRequisitionsQuery(warehouseId, status));
        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> CreateRequisition([FromBody] CreateStockRequisitionCommand command)
    {
        var id = await _mediator.Send(command);
        return CreatedAtAction(nameof(CreateRequisition), new { id }, id);
    }

    [HttpPost("{id:guid}/approve")]
    public async Task<IActionResult> ApproveRequisition(Guid id)
    {
        await _mediator.Send(new ApproveStockRequisitionCommand(id));
        return NoContent();
    }
}
