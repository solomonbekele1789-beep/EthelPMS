using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NGO.PMS.SharedKernel.Authorization;
using NGO.PMS.Assets.Application.Commands.StockTransfers.CreateStockTransfer;

namespace NGO.PMS.Assets.API.Controllers;

[ApiController]
[Route("api/v1/assets/transfers")]
[Authorize]
[RequireModule("assets")]
public class StockTransfersController : ControllerBase
{
    private readonly IMediator _mediator;

    public StockTransfersController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> CreateTransfer([FromBody] CreateStockTransferCommand command)
    {
        var id = await _mediator.Send(command);
        return CreatedAtAction(nameof(CreateTransfer), new { id }, id);
    }
}
