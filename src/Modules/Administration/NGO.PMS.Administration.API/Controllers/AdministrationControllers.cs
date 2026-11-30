using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NGO.PMS.Administration.Application.Commands;
using NGO.PMS.Administration.Application.Queries;
using NGO.PMS.SharedKernel.Authorization;

namespace NGO.PMS.Administration.API.Controllers;

[ApiController]
[Route("api/v1/administration")]
[Authorize]
public class AdministrationController : ControllerBase
{
    private readonly ISender _sender;
    public AdministrationController(ISender sender) => _sender = sender;

    [HttpGet("summary")]
    [RequirePermission("admin.requests.read")]
    public async Task<IActionResult> Summary() => Ok(await _sender.Send(new GetAdministrationSummaryQuery()));

    [HttpGet("facilities")]
    [RequirePermission("admin.facilities.read")]
    public async Task<IActionResult> ListFacilities() => Ok(await _sender.Send(new ListOfficeFacilitiesQuery()));

    [HttpPost("facilities")]
    [RequirePermission("admin.facilities.create")]
    public async Task<IActionResult> CreateFacility(CreateOfficeFacilityCommand command)
    {
        var id = await _sender.Send(command);
        return Created($"api/v1/administration/facilities/{id}", new { id });
    }

    [HttpGet("supplies")]
    [RequirePermission("admin.supplies.read")]
    public async Task<IActionResult> ListSupplies() => Ok(await _sender.Send(new ListOfficeSupplyItemsQuery()));

    [HttpPost("supplies")]
    [RequirePermission("admin.supplies.create")]
    public async Task<IActionResult> CreateSupply(CreateSupplyItemCommand command)
    {
        var id = await _sender.Send(command);
        return Created($"api/v1/administration/supplies/{id}", new { id });
    }

    [HttpPost("supplies/{id:guid}/adjust")]
    [RequirePermission("admin.supplies.update")]
    public async Task<IActionResult> AdjustSupply(Guid id, AdjustSupplyStockCommand command)
    {
        if (id != command.ItemId) return BadRequest();
        await _sender.Send(command);
        return NoContent();
    }

    [HttpGet("requests")]
    [RequirePermission("admin.requests.read")]
    public async Task<IActionResult> ListRequests() => Ok(await _sender.Send(new ListAdminRequestsQuery()));

    [HttpPost("requests")]
    [RequirePermission("admin.requests.create")]
    public async Task<IActionResult> CreateRequest(CreateAdminRequestCommand command)
    {
        var id = await _sender.Send(command);
        return Created($"api/v1/administration/requests/{id}", new { id });
    }

    [HttpPost("requests/{id:guid}/approve")]
    [RequirePermission("admin.requests.approve")]
    public async Task<IActionResult> ApproveRequest(Guid id)
    {
        await _sender.Send(new ApproveAdminRequestCommand(id));
        return NoContent();
    }

    [HttpPost("requests/{id:guid}/complete")]
    [RequirePermission("admin.requests.update")]
    public async Task<IActionResult> CompleteRequest(Guid id, [FromBody] CompleteAdminRequestCommand command)
    {
        if (id != command.RequestId) return BadRequest();
        await _sender.Send(command);
        return NoContent();
    }
}
