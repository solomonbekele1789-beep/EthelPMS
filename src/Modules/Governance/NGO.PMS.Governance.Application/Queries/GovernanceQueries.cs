using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Governance.Application.Abstractions;
using NGO.PMS.Governance.Application.DTOs;
using NGO.PMS.Governance.Domain.Enums;

namespace NGO.PMS.Governance.Application.Queries;

public sealed record ListBoardMembersQuery(bool? IsActive = null) : IRequest<IReadOnlyList<BoardMemberDto>>;

public sealed class ListBoardMembersQueryHandler : IRequestHandler<ListBoardMembersQuery, IReadOnlyList<BoardMemberDto>>
{
    private readonly IGovernanceDbContext _db;
    public ListBoardMembersQueryHandler(IGovernanceDbContext db) => _db = db;

    public async Task<IReadOnlyList<BoardMemberDto>> Handle(ListBoardMembersQuery request, CancellationToken cancellationToken)
    {
        var q = _db.BoardMembers.AsNoTracking().AsQueryable();
        if (request.IsActive.HasValue) q = q.Where(x => x.IsActive == request.IsActive.Value);
        return await q.OrderBy(x => x.Role).ThenBy(x => x.FullName)
            .Select(x => new BoardMemberDto(
                x.Id, x.FullName, x.Email, x.Phone, x.Role, x.TermStartDate, x.TermEndDate,
                x.ConflictOfInterestDeclared, x.CoiDeclaredAt, x.IsActive, x.Notes))
            .ToListAsync(cancellationToken);
    }
}

public sealed record ListGovernanceMeetingsQuery() : IRequest<IReadOnlyList<GovernanceMeetingDto>>;

public sealed class ListGovernanceMeetingsQueryHandler : IRequestHandler<ListGovernanceMeetingsQuery, IReadOnlyList<GovernanceMeetingDto>>
{
    private readonly IGovernanceDbContext _db;
    public ListGovernanceMeetingsQueryHandler(IGovernanceDbContext db) => _db = db;

    public async Task<IReadOnlyList<GovernanceMeetingDto>> Handle(ListGovernanceMeetingsQuery request, CancellationToken cancellationToken)
    {
        return await _db.GovernanceMeetings.AsNoTracking()
            .OrderByDescending(x => x.MeetingDate)
            .Select(x => new GovernanceMeetingDto(
                x.Id, x.Title, x.MeetingType, x.MeetingDate, x.Location,
                x.QuorumRequired, x.AttendeesCount, x.QuorumMet, x.Agenda, x.MinutesSummary, x.Status))
            .ToListAsync(cancellationToken);
    }
}

public sealed record ListBoardResolutionsQuery() : IRequest<IReadOnlyList<BoardResolutionDto>>;

public sealed class ListBoardResolutionsQueryHandler : IRequestHandler<ListBoardResolutionsQuery, IReadOnlyList<BoardResolutionDto>>
{
    private readonly IGovernanceDbContext _db;
    public ListBoardResolutionsQueryHandler(IGovernanceDbContext db) => _db = db;

    public async Task<IReadOnlyList<BoardResolutionDto>> Handle(ListBoardResolutionsQuery request, CancellationToken cancellationToken)
    {
        return await _db.BoardResolutions.AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new BoardResolutionDto(
                x.Id, x.ResolutionNumber, x.MeetingId, x.Title, x.Description,
                x.VotesFor, x.VotesAgainst, x.VotesAbstained, x.Status, x.EffectiveDate))
            .ToListAsync(cancellationToken);
    }
}

public sealed record ListOrganizationalPoliciesQuery() : IRequest<IReadOnlyList<OrganizationalPolicyDto>>;

public sealed class ListOrganizationalPoliciesQueryHandler : IRequestHandler<ListOrganizationalPoliciesQuery, IReadOnlyList<OrganizationalPolicyDto>>
{
    private readonly IGovernanceDbContext _db;
    public ListOrganizationalPoliciesQueryHandler(IGovernanceDbContext db) => _db = db;

    public async Task<IReadOnlyList<OrganizationalPolicyDto>> Handle(ListOrganizationalPoliciesQuery request, CancellationToken cancellationToken)
    {
        return await _db.OrganizationalPolicies.AsNoTracking()
            .OrderBy(x => x.PolicyCode)
            .Select(x => new OrganizationalPolicyDto(
                x.Id, x.PolicyCode, x.Title, x.Category, x.Version,
                x.EffectiveDate, x.NextReviewDate, x.Status, x.Summary))
            .ToListAsync(cancellationToken);
    }
}

public sealed record ListComplianceFilingsQuery(int? FiscalYear = null) : IRequest<IReadOnlyList<ComplianceFilingDto>>;

public sealed class ListComplianceFilingsQueryHandler : IRequestHandler<ListComplianceFilingsQuery, IReadOnlyList<ComplianceFilingDto>>
{
    private readonly IGovernanceDbContext _db;
    public ListComplianceFilingsQueryHandler(IGovernanceDbContext db) => _db = db;

    public async Task<IReadOnlyList<ComplianceFilingDto>> Handle(ListComplianceFilingsQuery request, CancellationToken cancellationToken)
    {
        var q = _db.ComplianceFilings.AsNoTracking().AsQueryable();
        if (request.FiscalYear.HasValue) q = q.Where(x => x.FiscalYear == request.FiscalYear.Value);
        return await q.OrderBy(x => x.DueDate)
            .Select(x => new ComplianceFilingDto(
                x.Id, x.Title, x.FilingType, x.RegulatoryBody, x.FiscalYear,
                x.DueDate, x.SubmittedDate, x.ReferenceNumber, x.Status, x.Notes))
            .ToListAsync(cancellationToken);
    }
}

public sealed record GetGovernanceSummaryQuery() : IRequest<GovernanceSummaryDto>;

public sealed class GetGovernanceSummaryQueryHandler : IRequestHandler<GetGovernanceSummaryQuery, GovernanceSummaryDto>
{
    private readonly IGovernanceDbContext _db;
    public GetGovernanceSummaryQueryHandler(IGovernanceDbContext db) => _db = db;

    public async Task<GovernanceSummaryDto> Handle(GetGovernanceSummaryQuery request, CancellationToken cancellationToken)
    {
        var activeBoard = await _db.BoardMembers.AsNoTracking().CountAsync(x => x.IsActive, cancellationToken);
        var scheduledMeetings = await _db.GovernanceMeetings.AsNoTracking().CountAsync(x => x.Status == MeetingStatus.Scheduled, cancellationToken);
        var passedResolutions = await _db.BoardResolutions.AsNoTracking().CountAsync(x => x.Status == ResolutionStatus.Passed || x.Status == ResolutionStatus.Implemented, cancellationToken);
        var activePolicies = await _db.OrganizationalPolicies.AsNoTracking().CountAsync(x => x.Status == PolicyStatus.Active, cancellationToken);
        var upcomingFilings = await _db.ComplianceFilings.AsNoTracking().CountAsync(x => x.Status == ComplianceStatus.Upcoming || x.Status == ComplianceStatus.InProgress, cancellationToken);
        var overdueFilings = await _db.ComplianceFilings.AsNoTracking().CountAsync(x => x.Status == ComplianceStatus.Overdue, cancellationToken);

        return new GovernanceSummaryDto(activeBoard, scheduledMeetings, passedResolutions, activePolicies, upcomingFilings, overdueFilings);
    }
}
