using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NGO.PMS.Settings.Application.SystemSettings.Commands.UpdateSystemSetting;
using NGO.PMS.Settings.Application.SystemSettings.Queries.GetSystemSettings;
using NGO.PMS.SharedKernel.Authorization;

namespace NGO.PMS.Settings.API.Controllers;

// SystemSettings are global across all tenants — only SuperAdmins may manage them.
// Using Authorize(Policy = "SuperAdmin") instead of [RequirePermission] so that
// no tenant admin role can ever gain access regardless of what permissions are assigned.
[ApiController]
[Route("api/v1/system-settings")]
[Authorize(Policy = "SuperAdmin")]
[RequireModule("settings")]
public class SystemSettingsController : ControllerBase
{
    private readonly ISender _sender;

    public SystemSettingsController(ISender sender) => _sender = sender;

    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? category = null)
    {
        var result = await _sender.Send(new GetSystemSettingsQuery(category), HttpContext.RequestAborted);
        return Ok(result);
    }

    [HttpPut("{key}")]
    public async Task<IActionResult> Update(string key, [FromBody] UpdateSystemSettingCommand command)
    {
        if (key != command.SettingKey)
            return BadRequest("Route key does not match command SettingKey.");

        await _sender.Send(command, HttpContext.RequestAborted);
        return NoContent();
    }
}
