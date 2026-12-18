using System.Text;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using NGO.PMS.ImportExport.Application.Abstractions;
using NGO.PMS.ImportExport.Application.Commands.CreateDataSyncConfig;
using NGO.PMS.ImportExport.Application.Commands.DeleteDataSyncConfig;
using NGO.PMS.ImportExport.Application.Commands.TriggerDataSync;
using NGO.PMS.ImportExport.Application.Commands.UpdateDataSyncConfig;
using NGO.PMS.ImportExport.Application.Queries.GetDataSyncConfigs;
using NGO.PMS.SharedKernel.Authorization;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.ImportExport.API.Controllers;

[ApiController]
[Route("api/v1/data-sync")]
[Authorize]
[RequireModule("importexport")]
public class DataSyncController : ControllerBase
{
    private readonly ISender _sender;
    private readonly IDataSyncExecutor _executor;

    public DataSyncController(ISender sender, IDataSyncExecutor executor)
    {
        _sender = sender;
        _executor = executor;
    }

    [HttpPost]
    [RequirePermission("importexport.sync.create")]
    public async Task<IActionResult> Create(CreateDataSyncConfigCommand command)
    {
        var id = await _sender.Send(command, HttpContext.RequestAborted);
        return Created($"api/v1/data-sync/{id}", new { id });
    }

    [HttpGet]
    [RequirePermission("importexport.sync.read")]
    public async Task<IActionResult> List()
        => Ok(await _sender.Send(new GetDataSyncConfigsQuery(), HttpContext.RequestAborted));

    [HttpPut("{id:guid}")]
    [RequirePermission("importexport.sync.update")]
    public async Task<IActionResult> Update(Guid id, UpdateDataSyncConfigCommand command)
    {
        if (id != command.Id) return BadRequest();
        await _sender.Send(command, HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission("importexport.sync.delete")]
    public async Task<IActionResult> Delete(Guid id)
    {
        await _sender.Send(new DeleteDataSyncConfigCommand(id), HttpContext.RequestAborted);
        return NoContent();
    }

    [HttpPost("{id:guid}/trigger")]
    [RequirePermission("importexport.sync.update")]
    public async Task<IActionResult> Trigger(Guid id)
    {
        var result = await _sender.Send(new TriggerDataSyncCommand(id), HttpContext.RequestAborted);
        return Ok(result);
    }

    [HttpPost("{id:guid}/test")]
    [RequirePermission("importexport.sync.read")]
    public async Task<IActionResult> TestConnection(Guid id)
    {
        var result = await _executor.TestConnectionAsync(id, HttpContext.RequestAborted);
        return Ok(result);
    }

    [HttpPost("{id:guid}/preview")]
    [RequirePermission("importexport.sync.read")]
    public async Task<IActionResult> PreviewSubmissions(Guid id, [FromQuery] int limit = 5)
    {
        var items = await _executor.PreviewSubmissionsAsync(id, limit, HttpContext.RequestAborted);
        return Ok(items);
    }

    /// <summary>
    /// Real-time webhook endpoint for KoboToolbox REST Services.
    /// Authenticate with X-Kobo-Secret header, Authorization header, or ?secret= matching the config's ApiKey.
    /// </summary>
    [HttpPost("kobo/webhook/{id:guid}")]
    [AllowAnonymous]
    public async Task<IActionResult> KoboWebhook(Guid id, [FromQuery] string? secret = null)
    {
        var orgId = await _executor.ResolveWebhookOrganizationIdAsync(id, HttpContext.RequestAborted);
        if (orgId is null)
            return NotFound();

        string rawJson;
        using (var reader = new StreamReader(Request.Body, Encoding.UTF8))
        {
            rawJson = await reader.ReadToEndAsync(HttpContext.RequestAborted);
        }

        if (string.IsNullOrWhiteSpace(rawJson))
            return BadRequest(new { message = "Webhook JSON payload is empty." });

        var providedSecret = Request.Headers["X-Kobo-Secret"].FirstOrDefault()
            ?? secret
            ?? ExtractBearerOrToken(Request.Headers.Authorization.FirstOrDefault());

        using var _ = BackgroundOrganizationContext.Use(orgId.Value);
        try
        {
            var result = await _executor.ProcessWebhookAsync(id, rawJson, providedSecret, HttpContext.RequestAborted);
            return Ok(result);
        }
        catch (UnauthorizedAccessException ex)
        {
            return Unauthorized(new { message = ex.Message });
        }
    }

    private static string? ExtractBearerOrToken(string? authHeader)
    {
        if (string.IsNullOrWhiteSpace(authHeader)) return null;
        if (authHeader.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase))
            return authHeader["Bearer ".Length..].Trim();
        if (authHeader.StartsWith("Token ", StringComparison.OrdinalIgnoreCase))
            return authHeader["Token ".Length..].Trim();
        return authHeader.Trim();
    }
}
