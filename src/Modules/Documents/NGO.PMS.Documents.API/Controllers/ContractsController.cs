using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NGO.PMS.SharedKernel.Authorization;
using NGO.PMS.Documents.Application.Commands;
using NGO.PMS.Documents.Application.Queries;
using NGO.PMS.Documents.Domain.Entities;

namespace NGO.PMS.Documents.API.Controllers;

[ApiController]
[Route("api/v1/documents/contracts")]
[Authorize]
[RequireModule("documents")]
public class ContractsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ContractsController(IMediator mediator)
    {
        _mediator = mediator;
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> CreateContract([FromBody] CreateContractRecordCommand command)
    {
        var id = await _mediator.Send(command);
        return CreatedAtAction(nameof(CreateContract), new { id }, id);
    }

    [HttpGet("expiring")]
    public async Task<ActionResult<List<ContractRecord>>> GetExpiringContracts([FromQuery] int daysAhead = 30)
    {
        var query = new GetExpiringContractsQuery(daysAhead);
        var contracts = await _mediator.Send(query);
        return Ok(contracts);
    }
}
