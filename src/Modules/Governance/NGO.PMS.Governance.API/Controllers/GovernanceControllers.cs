using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NGO.PMS.Governance.Application.Commands;
using NGO.PMS.Governance.Application.Queries;
using NGO.PMS.SharedKernel.Authorization;

namespace NGO.PMS.Governance.API.Controllers;

[ApiController]
[Route("api/v1/governance/board-members")]
[Authorize]
public class BoardMembersController : ControllerBase
{
    private readonly ISender _sender;
    public BoardMembersController(ISender sender) => _sender = sender;

    [HttpGet("summary")]
    [RequirePermission("governance.board.read")]
    public async Task<IActionResult> Summary() => Ok(await _sender.Send(new GetGovernanceSummaryQuery()));

    [HttpGet]
    [RequirePermission("governance.board.read")]
    public async Task<IActionResult> List([FromQuery] bool? isActive = null)
        => Ok(await _sender.Send(new ListBoardMembersQuery(isActive)));

    [HttpPost]
    [RequirePermission("governance.board.create")]
    public async Task<IActionResult> Create(CreateBoardMemberCommand command)
    {
        var id = await _sender.Send(command);
        return Created($"api/v1/governance/board-members/{id}", new { id });
    }

    [HttpPost("{id:guid}/declare-coi")]
    [RequirePermission("governance.board.update")]
    public async Task<IActionResult> DeclareCoi(Guid id, [FromBody] DeclareCoiCommand command)
    {
        if (id != command.BoardMemberId) return BadRequest();
        await _sender.Send(command);
        return NoContent();
    }

    [HttpPost("{id:guid}/deactivate")]
    [RequirePermission("governance.board.update")]
    public async Task<IActionResult> Deactivate(Guid id)
    {
        await _sender.Send(new DeactivateBoardMemberCommand(id));
        return NoContent();
    }
}

[ApiController]
[Route("api/v1/governance/meetings")]
[Authorize]
public class GovernanceMeetingsController : ControllerBase
{
    private readonly ISender _sender;
    public GovernanceMeetingsController(ISender sender) => _sender = sender;

    [HttpGet]
    [RequirePermission("governance.meetings.read")]
    public async Task<IActionResult> List() => Ok(await _sender.Send(new ListGovernanceMeetingsQuery()));

    [HttpPost]
    [RequirePermission("governance.meetings.create")]
    public async Task<IActionResult> Schedule(ScheduleGovernanceMeetingCommand command)
    {
        var id = await _sender.Send(command);
        return Created($"api/v1/governance/meetings/{id}", new { id });
    }

    [HttpPost("{id:guid}/minutes")]
    [RequirePermission("governance.meetings.update")]
    public async Task<IActionResult> RecordMinutes(Guid id, RecordMeetingMinutesCommand command)
    {
        if (id != command.MeetingId) return BadRequest();
        await _sender.Send(command);
        return NoContent();
    }
}

[ApiController]
[Route("api/v1/governance/resolutions")]
[Authorize]
public class BoardResolutionsController : ControllerBase
{
    private readonly ISender _sender;
    public BoardResolutionsController(ISender sender) => _sender = sender;

    [HttpGet]
    [RequirePermission("governance.resolutions.read")]
    public async Task<IActionResult> List() => Ok(await _sender.Send(new ListBoardResolutionsQuery()));

    [HttpPost]
    [RequirePermission("governance.resolutions.create")]
    public async Task<IActionResult> Create(CreateBoardResolutionCommand command)
    {
        var id = await _sender.Send(command);
        return Created($"api/v1/governance/resolutions/{id}", new { id });
    }

    [HttpPost("{id:guid}/vote")]
    [RequirePermission("governance.resolutions.update")]
    public async Task<IActionResult> RecordVote(Guid id, RecordResolutionVoteCommand command)
    {
        if (id != command.ResolutionId) return BadRequest();
        await _sender.Send(command);
        return NoContent();
    }

    [HttpPost("{id:guid}/implement")]
    [RequirePermission("governance.resolutions.update")]
    public async Task<IActionResult> MarkImplemented(Guid id)
    {
        await _sender.Send(new MarkResolutionImplementedCommand(id));
        return NoContent();
    }
}

[ApiController]
[Route("api/v1/governance")]
[Authorize]
public class PoliciesAndComplianceController : ControllerBase
{
    private readonly ISender _sender;
    public PoliciesAndComplianceController(ISender sender) => _sender = sender;

    [HttpGet("policies")]
    [RequirePermission("governance.policies.read")]
    public async Task<IActionResult> ListPolicies() => Ok(await _sender.Send(new ListOrganizationalPoliciesQuery()));

    [HttpPost("policies")]
    [RequirePermission("governance.policies.create")]
    public async Task<IActionResult> CreatePolicy(CreateOrganizationalPolicyCommand command)
    {
        var id = await _sender.Send(command);
        return Created($"api/v1/governance/policies/{id}", new { id });
    }

    [HttpPost("policies/{id:guid}/approve")]
    [RequirePermission("governance.policies.update")]
    public async Task<IActionResult> ApprovePolicy(Guid id)
    {
        await _sender.Send(new ApproveOrganizationalPolicyCommand(id));
        return NoContent();
    }

    [HttpGet("compliance")]
    [RequirePermission("governance.compliance.read")]
    public async Task<IActionResult> ListCompliance([FromQuery] int? fiscalYear = null)
        => Ok(await _sender.Send(new ListComplianceFilingsQuery(fiscalYear)));

    [HttpPost("compliance")]
    [RequirePermission("governance.compliance.create")]
    public async Task<IActionResult> CreateCompliance(CreateComplianceFilingCommand command)
    {
        var id = await _sender.Send(command);
        return Created($"api/v1/governance/compliance/{id}", new { id });
    }

    [HttpPost("compliance/{id:guid}/submit")]
    [RequirePermission("governance.compliance.update")]
    public async Task<IActionResult> SubmitCompliance(Guid id, SubmitComplianceFilingCommand command)
    {
        if (id != command.FilingId) return BadRequest();
        await _sender.Send(command);
        return NoContent();
    }

    [HttpPost("compliance/{id:guid}/approve")]
    [RequirePermission("governance.compliance.update")]
    public async Task<IActionResult> ApproveCompliance(Guid id, ApproveComplianceFilingCommand command)
    {
        if (id != command.FilingId) return BadRequest();
        await _sender.Send(command);
        return NoContent();
    }
}
