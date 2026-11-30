using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NGO.PMS.PlatformAdmin.Application.Subscriptions.Commands.CreateSubscriptionPackage;
using NGO.PMS.PlatformAdmin.Application.Subscriptions.Commands.UpdateSubscriptionPackage;
using NGO.PMS.PlatformAdmin.Application.Subscriptions.Queries.ListSubscriptionPackages;

namespace NGO.PMS.PlatformAdmin.API.Controllers;

[ApiController]
[Route("api/v1/platform/subscriptions")]
[Route("api/v1/platform/packages")]
[Authorize(Policy = "SuperAdmin")]
public class SubscriptionsController : ControllerBase
{
    private readonly ISender _mediator;
    public SubscriptionsController(ISender mediator) => _mediator = mediator;

    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct)
    {
        var result = await _mediator.Send(new ListSubscriptionPackagesQuery(), ct);
        return Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSubscriptionPackageCommand command, CancellationToken ct)
    {
        var id = await _mediator.Send(command, ct);
        return CreatedAtAction(nameof(List), new { }, new { id });
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateSubscriptionPackageRequest request, CancellationToken ct)
    {
        var command = new UpdateSubscriptionPackageCommand(
            id,
            request.Name,
            request.MaxUsers,
            request.MaxProjects,
            request.IncludedModules,
            request.PriceMonthlyUsd);

        await _mediator.Send(command, ct);
        return NoContent();
    }
}

public record UpdateSubscriptionPackageRequest(
    string Name,
    int MaxUsers,
    int MaxProjects,
    string[] IncludedModules,
    decimal PriceMonthlyUsd);
