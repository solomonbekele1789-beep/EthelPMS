using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NGO.PMS.Monitoring.API.Permissions;
using NGO.PMS.Monitoring.Application.Commands.UpdateAlertThreshold;
using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Application.Queries.GetAlertThresholds;
using NGO.PMS.SharedKernel.Authorization;

namespace NGO.PMS.Monitoring.API.Controllers;

[ApiController]
[Route("api/monitoring/thresholds")]
[Authorize]
public sealed class AlertThresholdsController : ControllerBase
{
    private readonly ISender _sender;

    public AlertThresholdsController(ISender sender) => _sender = sender;

    [HttpGet]
    [RequirePermission(MonitoringPermissions.ViewHealth)]
    public async Task<ActionResult<List<AlertThresholdDto>>> GetThresholds()
    {
        var result = await _sender.Send(new GetAlertThresholdsQuery(), HttpContext.RequestAborted);
        return Ok(result);
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(MonitoringPermissions.ManageThresholds)]
    public async Task<ActionResult<AlertThresholdDto>> UpdateThreshold(
        Guid id,
        [FromBody] UpdateAlertThresholdRequest request)
    {
        var result = await _sender.Send(
            new UpdateAlertThresholdCommand(
                id,
                request.WarningThreshold,
                request.CriticalThreshold,
                request.EvaluationWindowMinutes,
                request.ConsecutiveBreachesForIncident,
                request.IsEnabled),
            HttpContext.RequestAborted);
        return Ok(result);
    }
}

public sealed record UpdateAlertThresholdRequest(
    decimal WarningThreshold,
    decimal CriticalThreshold,
    int EvaluationWindowMinutes,
    int ConsecutiveBreachesForIncident,
    bool IsEnabled);
