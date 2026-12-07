using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NGO.PMS.SharedKernel.Authorization;
using NGO.PMS.Assets.Application.Commands.StockBatches.CreateStockBatch;
using NGO.PMS.Assets.Application.Queries.ListStockBatches;

namespace NGO.PMS.Assets.API.Controllers;

[ApiController]
[Route("api/v1/assets/stock-batches")]
[Authorize]
[RequireModule("assets")]
public class StockBatchesController : ControllerBase
{
    private readonly IMediator _mediator;

    public StockBatchesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<ActionResult<List<StockBatchDto>>> ListStockBatches(
        [FromQuery] Guid? warehouseId,
        [FromQuery] Guid? stockItemId,
        [FromQuery] bool expiringOnly = false)
    {
        var result = await _mediator.Send(new ListStockBatchesQuery(warehouseId, stockItemId, expiringOnly));
        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> CreateStockBatch([FromBody] CreateStockBatchCommand command)
    {
        var id = await _mediator.Send(command);
        return CreatedAtAction(nameof(CreateStockBatch), new { id }, id);
    }
}
