using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.API.Audit;
using NGO.PMS.Identity.Application.Users.Queries.GetActiveUserCount;
using NGO.PMS.Notifications.Application.Queries.GetUnreadCount;
using NGO.PMS.Participants.Application.Participants.Queries.GetTotalParticipantCount;
using NGO.PMS.Projects.Application.Projects.Queries.GetActiveProjectCount;
using NGO.PMS.Risk.Application.Risks.Queries.GetOpenRiskCount;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.Tasks.Application.Queries.GetPendingTaskCount;

namespace NGO.PMS.API.Controllers;

[ApiController]
[Route("api/v1/dashboard")]
[Authorize]
public sealed class DashboardController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly AuditDbContext _auditDb;
    private readonly ICurrentUserService _currentUser;

    public DashboardController(
        IMediator mediator,
        AuditDbContext auditDb,
        ICurrentUserService currentUser)
    {
        _mediator = mediator;
        _auditDb = auditDb;
        _currentUser = currentUser;
    }

    /// <summary>
    /// Returns the authenticated user's KPI summary counts for the dashboard.
    /// Each module count is fetched independently; failures fall back to 0.
    /// </summary>
    [HttpGet("summary")]
    public async Task<IActionResult> GetSummary(CancellationToken ct)
    {
        // Fan out all count queries in parallel — a single module failure returns 0 gracefully.
        var projectsTask       = SafeCount(() => _mediator.Send(new GetActiveProjectCountQuery(), ct));
        var tasksTask          = SafeCount(() => _mediator.Send(new GetPendingTaskCountQuery(), ct));
        var risksTask          = SafeCount(() => _mediator.Send(new GetOpenRiskCountQuery(), ct));
        var notificationsTask  = SafeCount(async () => (await _mediator.Send(new GetUnreadCountQuery(), ct)).Count);
        var participantsTask   = SafeCount(() => _mediator.Send(new GetTotalParticipantCountQuery(), ct));
        var usersTask          = SafeCount(() => _mediator.Send(new GetActiveUserCountQuery(), ct));

        await Task.WhenAll(projectsTask, tasksTask, risksTask, notificationsTask, participantsTask, usersTask);

        return Ok(new DashboardKpiDto(
            ActiveProjects:       projectsTask.Result,
            PendingTasks:         tasksTask.Result,
            OpenRisks:            risksTask.Result,
            UnreadNotifications:  notificationsTask.Result,
            TotalBeneficiaries:   participantsTask.Result,
            TotalUsers:           usersTask.Result));
    }

    /// <summary>
    /// Returns the last 20 audit log entries for the current tenant,
    /// ordered by most recent first.
    /// </summary>
    [HttpGet("recent-activity")]
    public async Task<IActionResult> GetRecentActivity(CancellationToken ct)
    {
        var orgId = _currentUser.OrganizationId;

        var entries = await _auditDb.AuditLogs
            .AsNoTracking()
            .Where(a => a.OrganizationId == orgId)
            .OrderByDescending(a => a.Timestamp)
            .Take(20)
            .Select(a => new RecentActivityDto(
                a.Id.ToString(),
                BuildDescription(a.Operation, a.TableName),
                SchemaToModule(a.SchemaName),
                a.Timestamp,
                a.UserEmail))
            .ToListAsync(ct);

        return Ok(entries);
    }

    // ── Helpers ──────────────────────────────────────────────────────────────

    private static async Task<int> SafeCount(Func<Task<int>> fn)
    {
        try   { return await fn(); }
        catch { return 0; }
    }

    private static string BuildDescription(string operation, string tableName)
    {
        // e.g. "INSERT" on "projects" → "Created project"
        var entity = tableName.TrimEnd('s').Replace('_', ' ');
        return operation switch
        {
            "INSERT" => $"Created {entity}",
            "UPDATE" => $"Updated {entity}",
            "DELETE" => $"Deleted {entity}",
            _        => $"{operation} on {entity}"
        };
    }

    private static string SchemaToModule(string schema) => schema switch
    {
        "projects"      => "Projects",
        "tasks"         => "Tasks",
        "risks"         => "Risk",
        "identity"      => "Identity",
        "notifications" => "Notifications",
        "participants"  => "Participants",
        "procurement"   => "Procurement",
        "fund_accounting" => "Finance",
        "documents"     => "Documents",
        "planning"      => "Planning",
        "reporting"     => "Reporting",
        "meal"          => "MEAL",
        "donors"        => "Donors",
        "training"      => "Training",
        "travel"        => "Travel",
        _               => schema
    };
}

public sealed record DashboardKpiDto(
    int ActiveProjects,
    int PendingTasks,
    int OpenRisks,
    int UnreadNotifications,
    int TotalBeneficiaries,
    int TotalUsers);

public sealed record RecentActivityDto(
    string Id,
    string Description,
    string Module,
    DateTimeOffset CreatedAt,
    string? ActorName);
