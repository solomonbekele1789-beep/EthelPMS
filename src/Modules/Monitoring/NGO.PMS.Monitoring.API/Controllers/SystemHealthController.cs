using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NGO.PMS.Monitoring.API.Permissions;
using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Application.Queries.GetPlatformHealthDashboard;
using NGO.PMS.Monitoring.Application.Queries.GetSystemHealthSummary;
using NGO.PMS.Monitoring.Application.Queries.GetTenantHealth;
using NGO.PMS.SharedKernel.Authorization;

namespace NGO.PMS.Monitoring.API.Controllers;

[ApiController]
[Route("api/monitoring/health")]
[Authorize]
public sealed class SystemHealthController : ControllerBase
{
    private readonly ISender _sender;

    public SystemHealthController(ISender sender) => _sender = sender;

    [HttpGet("summary")]
    [RequirePermission(MonitoringPermissions.ViewHealth)]
    public async Task<ActionResult<SystemHealthSummaryDto>> GetSummary()
    {
        var result = await _sender.Send(new GetSystemHealthSummaryQuery(), HttpContext.RequestAborted);
        return Ok(result);
    }

    [HttpGet("tenants")]
    [RequirePermission(MonitoringPermissions.ViewHealth)]
    public async Task<ActionResult<List<TenantHealthDto>>> GetTenantHealth()
    {
        var result = await _sender.Send(new GetTenantHealthQuery(), HttpContext.RequestAborted);
        return Ok(result);
    }

    [HttpGet("dashboard")]
    [RequirePermission(MonitoringPermissions.ViewHealth)]
    public async Task<ActionResult<PlatformHealthDashboardDto>> GetDashboard()
    {
        var result = await _sender.Send(new GetPlatformHealthDashboardQuery(), HttpContext.RequestAborted);
        return Ok(result);
    }
}
