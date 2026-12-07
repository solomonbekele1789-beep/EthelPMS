using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NGO.PMS.SharedKernel.Authorization;
using NGO.PMS.Assets.Application.Commands.Warehouses.CreateWarehouse;
using NGO.PMS.Assets.Application.Queries.ListWarehouses;

namespace NGO.PMS.Assets.API.Controllers;

[ApiController]
[Route("api/v1/assets/warehouses")]
[Authorize]
[RequireModule("assets")]
public class WarehousesController : ControllerBase
{
    private readonly IMediator _mediator;

    public WarehousesController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpGet]
    public async Task<ActionResult<List<WarehouseDto>>> ListWarehouses([FromQuery] bool activeOnly = false)
    {
        var result = await _mediator.Send(new ListWarehousesQuery(activeOnly));
        return Ok(result);
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> CreateWarehouse([FromBody] CreateWarehouseCommand command)
    {
        var id = await _mediator.Send(command);
        return CreatedAtAction(nameof(CreateWarehouse), new { id }, id);
    }
}
