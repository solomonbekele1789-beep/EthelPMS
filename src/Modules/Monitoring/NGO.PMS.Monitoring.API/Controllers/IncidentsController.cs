using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NGO.PMS.Monitoring.API.Permissions;
using NGO.PMS.Monitoring.Application.Commands.AcknowledgeIncident;
using NGO.PMS.Monitoring.Application.Commands.AddIncidentNote;
using NGO.PMS.Monitoring.Application.Commands.AssignIncident;
using NGO.PMS.Monitoring.Application.Commands.ReopenIncident;
using NGO.PMS.Monitoring.Application.Commands.ResolveIncident;
using NGO.PMS.Monitoring.Application.Commands.StartInvestigation;
using NGO.PMS.Monitoring.Application.DTOs;
using NGO.PMS.Monitoring.Application.Queries.GetIncidentDetail;
using NGO.PMS.Monitoring.Application.Queries.GetIncidents;
using NGO.PMS.Monitoring.Domain.Enums;
using NGO.PMS.SharedKernel.Api;
using NGO.PMS.SharedKernel.Authorization;

namespace NGO.PMS.Monitoring.API.Controllers;

[ApiController]
[Route("api/monitoring/incidents")]
[Authorize]
public sealed class IncidentsController : ControllerBase
{
    private readonly ISender _sender;

    public IncidentsController(ISender sender) => _sender = sender;

    [HttpGet]
    [RequirePermission(MonitoringPermissions.ViewIncidents)]
    public async Task<ActionResult<PagedResponse<IncidentSummaryDto>>> GetIncidents(
        [FromQuery] IncidentScope? scope,
        [FromQuery] IncidentSeverity[]? severity,
        [FromQuery] IncidentStatus[]? status,
        [FromQuery] string? module,
        [FromQuery] Guid? tenantId,
        [FromQuery] DateTimeOffset? fromDate,
        [FromQuery] DateTimeOffset? toDate,
        [FromQuery] string? search,
        [FromQuery] string? searchTerm,
        [FromQuery] string? sortBy,
        [FromQuery] string? sortDirection,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20)
    {
        var query = new GetIncidentsQuery
        {
            Scope = scope,
            Severity = severity,
            Status = status,
            Module = module,
            TenantId = tenantId,
            FromDate = fromDate,
            ToDate = toDate,
            Search = search,
            SearchTerm = searchTerm,
            SortBy = sortBy,
            SortDir = string.IsNullOrWhiteSpace(sortDirection) ? "desc" : sortDirection,
            Page = page,
            PageSize = pageSize
        };

        var result = await _sender.Send(query, HttpContext.RequestAborted);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(MonitoringPermissions.ViewIncidents)]
    public async Task<ActionResult<IncidentDetailDto>> GetIncidentDetail(Guid id)
    {
        var result = await _sender.Send(new GetIncidentDetailQuery(id), HttpContext.RequestAborted);
        return Ok(result);
    }

    [HttpPost("{id:guid}/acknowledge")]
    [RequirePermission(MonitoringPermissions.ManageIncidents)]
    public async Task<IActionResult> Acknowledge(Guid id)
    {
        await _sender.Send(new AcknowledgeIncidentCommand(id), HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpPost("{id:guid}/assign")]
    [RequirePermission(MonitoringPermissions.ManageIncidents)]
    public async Task<IActionResult> Assign(Guid id, [FromBody] AssignIncidentRequest request)
    {
        await _sender.Send(new AssignIncidentCommand(id, request.AssignedTo), HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpPost("{id:guid}/investigate")]
    [RequirePermission(MonitoringPermissions.ManageIncidents)]
    public async Task<IActionResult> StartInvestigation(Guid id)
    {
        await _sender.Send(new StartInvestigationCommand(id), HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpPost("{id:guid}/resolve")]
    [RequirePermission(MonitoringPermissions.ManageIncidents)]
    public async Task<IActionResult> Resolve(Guid id, [FromBody] ResolveIncidentRequest? request)
    {
        await _sender.Send(
            new ResolveIncidentCommand(id, request?.ResolutionNote),
            HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpPost("{id:guid}/reopen")]
    [RequirePermission(MonitoringPermissions.ManageIncidents)]
    public async Task<IActionResult> Reopen(Guid id)
    {
        await _sender.Send(new ReopenIncidentCommand(id), HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpPost("{id:guid}/notes")]
    [RequirePermission(MonitoringPermissions.ManageIncidents)]
    public async Task<ActionResult<IncidentNoteDto>> AddNote(Guid id, [FromBody] AddIncidentNoteRequest request)
    {
        var note = await _sender.Send(
            new AddIncidentNoteCommand(id, request.Content),
            HttpContext.RequestAborted);
        return Ok(note);
    }
}

public sealed record AssignIncidentRequest(Guid AssignedTo);
public sealed record ResolveIncidentRequest(string? ResolutionNote);
public sealed record AddIncidentNoteRequest(string Content);
