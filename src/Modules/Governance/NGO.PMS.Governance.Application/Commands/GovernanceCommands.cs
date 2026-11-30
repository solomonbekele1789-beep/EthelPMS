using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using NGO.PMS.Governance.Application.Abstractions;
using NGO.PMS.Governance.Domain.Entities;
using NGO.PMS.Governance.Domain.Enums;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Governance.Application.Commands;

public sealed record CreateBoardMemberCommand(
    string FullName,
    BoardMemberRole Role,
    DateTime TermStartDate,
    DateTime? TermEndDate = null,
    string? Email = null,
    string? Phone = null,
    string? Notes = null) : IRequest<Guid>;

public sealed class CreateBoardMemberCommandValidator : AbstractValidator<CreateBoardMemberCommand>
{
    public CreateBoardMemberCommandValidator()
    {
        RuleFor(x => x.FullName).NotEmpty().MaximumLength(200);
    }
}

public sealed class CreateBoardMemberCommandHandler : IRequestHandler<CreateBoardMemberCommand, Guid>
{
    private readonly IGovernanceDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CreateBoardMemberCommandHandler(IGovernanceDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(CreateBoardMemberCommand request, CancellationToken cancellationToken)
    {
        var member = BoardMember.Create(
            request.FullName, request.Role, request.TermStartDate,
            _currentUser.OrganizationId, request.TermEndDate, request.Email, request.Phone, request.Notes);
        _db.BoardMembers.Add(member);
        await _db.SaveChangesAsync(cancellationToken);
        return member.Id;
    }
}

public sealed record DeclareCoiCommand(Guid BoardMemberId, string? Notes = null) : IRequest;

public sealed class DeclareCoiCommandHandler : IRequestHandler<DeclareCoiCommand>
{
    private readonly IGovernanceDbContext _db;
    public DeclareCoiCommandHandler(IGovernanceDbContext db) => _db = db;

    public async Task Handle(DeclareCoiCommand request, CancellationToken cancellationToken)
    {
        var member = await _db.BoardMembers.FirstOrDefaultAsync(x => x.Id == request.BoardMemberId, cancellationToken)
            ?? throw new KeyNotFoundException($"Board member {request.BoardMemberId} not found.");
        member.DeclareConflictOfInterest(request.Notes);
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed record DeactivateBoardMemberCommand(Guid BoardMemberId) : IRequest;

public sealed class DeactivateBoardMemberCommandHandler : IRequestHandler<DeactivateBoardMemberCommand>
{
    private readonly IGovernanceDbContext _db;
    public DeactivateBoardMemberCommandHandler(IGovernanceDbContext db) => _db = db;

    public async Task Handle(DeactivateBoardMemberCommand request, CancellationToken cancellationToken)
    {
        var member = await _db.BoardMembers.FirstOrDefaultAsync(x => x.Id == request.BoardMemberId, cancellationToken)
            ?? throw new KeyNotFoundException($"Board member {request.BoardMemberId} not found.");
        member.Deactivate();
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed record ScheduleGovernanceMeetingCommand(
    string Title,
    MeetingType MeetingType,
    DateTime MeetingDate,
    int QuorumRequired,
    string? Location = null,
    string? Agenda = null) : IRequest<Guid>;

public sealed class ScheduleGovernanceMeetingCommandValidator : AbstractValidator<ScheduleGovernanceMeetingCommand>
{
    public ScheduleGovernanceMeetingCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(250);
        RuleFor(x => x.QuorumRequired).GreaterThanOrEqualTo(1);
    }
}

public sealed class ScheduleGovernanceMeetingCommandHandler : IRequestHandler<ScheduleGovernanceMeetingCommand, Guid>
{
    private readonly IGovernanceDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public ScheduleGovernanceMeetingCommandHandler(IGovernanceDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(ScheduleGovernanceMeetingCommand request, CancellationToken cancellationToken)
    {
        var meeting = GovernanceMeeting.Create(
            request.Title, request.MeetingType, request.MeetingDate,
            request.QuorumRequired, _currentUser.OrganizationId, request.Location, request.Agenda);
        _db.GovernanceMeetings.Add(meeting);
        await _db.SaveChangesAsync(cancellationToken);
        return meeting.Id;
    }
}

public sealed record RecordMeetingMinutesCommand(Guid MeetingId, int AttendeesCount, string MinutesSummary, Guid? DocumentId = null) : IRequest;

public sealed class RecordMeetingMinutesCommandHandler : IRequestHandler<RecordMeetingMinutesCommand>
{
    private readonly IGovernanceDbContext _db;
    public RecordMeetingMinutesCommandHandler(IGovernanceDbContext db) => _db = db;

    public async Task Handle(RecordMeetingMinutesCommand request, CancellationToken cancellationToken)
    {
        var meeting = await _db.GovernanceMeetings.FirstOrDefaultAsync(x => x.Id == request.MeetingId, cancellationToken)
            ?? throw new KeyNotFoundException($"Meeting {request.MeetingId} not found.");
        meeting.RecordMinutes(request.AttendeesCount, request.MinutesSummary, request.DocumentId);
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed record CreateBoardResolutionCommand(
    string ResolutionNumber,
    string Title,
    string Description,
    Guid? MeetingId = null,
    DateTime? EffectiveDate = null) : IRequest<Guid>;

public sealed class CreateBoardResolutionCommandValidator : AbstractValidator<CreateBoardResolutionCommand>
{
    public CreateBoardResolutionCommandValidator()
    {
        RuleFor(x => x.ResolutionNumber).NotEmpty().MaximumLength(60);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(250);
        RuleFor(x => x.Description).NotEmpty().MaximumLength(2000);
    }
}

public sealed class CreateBoardResolutionCommandHandler : IRequestHandler<CreateBoardResolutionCommand, Guid>
{
    private readonly IGovernanceDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CreateBoardResolutionCommandHandler(IGovernanceDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(CreateBoardResolutionCommand request, CancellationToken cancellationToken)
    {
        var res = BoardResolution.Create(
            request.ResolutionNumber, request.Title, request.Description,
            _currentUser.OrganizationId, request.MeetingId, request.EffectiveDate, _currentUser.UserId);
        _db.BoardResolutions.Add(res);
        await _db.SaveChangesAsync(cancellationToken);
        return res.Id;
    }
}

public sealed record RecordResolutionVoteCommand(Guid ResolutionId, int VotesFor, int VotesAgainst, int VotesAbstained) : IRequest;

public sealed class RecordResolutionVoteCommandHandler : IRequestHandler<RecordResolutionVoteCommand>
{
    private readonly IGovernanceDbContext _db;
    public RecordResolutionVoteCommandHandler(IGovernanceDbContext db) => _db = db;

    public async Task Handle(RecordResolutionVoteCommand request, CancellationToken cancellationToken)
    {
        var res = await _db.BoardResolutions.FirstOrDefaultAsync(x => x.Id == request.ResolutionId, cancellationToken)
            ?? throw new KeyNotFoundException($"Resolution {request.ResolutionId} not found.");
        res.RecordVote(request.VotesFor, request.VotesAgainst, request.VotesAbstained);
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed record MarkResolutionImplementedCommand(Guid ResolutionId) : IRequest;

public sealed class MarkResolutionImplementedCommandHandler : IRequestHandler<MarkResolutionImplementedCommand>
{
    private readonly IGovernanceDbContext _db;
    public MarkResolutionImplementedCommandHandler(IGovernanceDbContext db) => _db = db;

    public async Task Handle(MarkResolutionImplementedCommand request, CancellationToken cancellationToken)
    {
        var res = await _db.BoardResolutions.FirstOrDefaultAsync(x => x.Id == request.ResolutionId, cancellationToken)
            ?? throw new KeyNotFoundException($"Resolution {request.ResolutionId} not found.");
        res.MarkImplemented();
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed record CreateOrganizationalPolicyCommand(
    string PolicyCode,
    string Title,
    string Category,
    string Version,
    DateTime EffectiveDate,
    DateTime? NextReviewDate = null,
    string? Summary = null) : IRequest<Guid>;

public sealed class CreateOrganizationalPolicyCommandValidator : AbstractValidator<CreateOrganizationalPolicyCommand>
{
    public CreateOrganizationalPolicyCommandValidator()
    {
        RuleFor(x => x.PolicyCode).NotEmpty().MaximumLength(50);
        RuleFor(x => x.Title).NotEmpty().MaximumLength(250);
        RuleFor(x => x.Category).NotEmpty().MaximumLength(100);
    }
}

public sealed class CreateOrganizationalPolicyCommandHandler : IRequestHandler<CreateOrganizationalPolicyCommand, Guid>
{
    private readonly IGovernanceDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CreateOrganizationalPolicyCommandHandler(IGovernanceDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(CreateOrganizationalPolicyCommand request, CancellationToken cancellationToken)
    {
        var policy = OrganizationalPolicy.Create(
            request.PolicyCode, request.Title, request.Category, request.Version,
            request.EffectiveDate, _currentUser.OrganizationId, request.NextReviewDate, request.Summary);
        _db.OrganizationalPolicies.Add(policy);
        await _db.SaveChangesAsync(cancellationToken);
        return policy.Id;
    }
}

public sealed record ApproveOrganizationalPolicyCommand(Guid PolicyId) : IRequest;

public sealed class ApproveOrganizationalPolicyCommandHandler : IRequestHandler<ApproveOrganizationalPolicyCommand>
{
    private readonly IGovernanceDbContext _db;
    public ApproveOrganizationalPolicyCommandHandler(IGovernanceDbContext db) => _db = db;

    public async Task Handle(ApproveOrganizationalPolicyCommand request, CancellationToken cancellationToken)
    {
        var policy = await _db.OrganizationalPolicies.FirstOrDefaultAsync(x => x.Id == request.PolicyId, cancellationToken)
            ?? throw new KeyNotFoundException($"Policy {request.PolicyId} not found.");
        policy.Approve();
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed record CreateComplianceFilingCommand(
    string Title,
    ComplianceFilingType FilingType,
    string RegulatoryBody,
    int FiscalYear,
    DateTime DueDate,
    string? Notes = null) : IRequest<Guid>;

public sealed class CreateComplianceFilingCommandValidator : AbstractValidator<CreateComplianceFilingCommand>
{
    public CreateComplianceFilingCommandValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(250);
        RuleFor(x => x.RegulatoryBody).NotEmpty().MaximumLength(120);
        RuleFor(x => x.FiscalYear).InclusiveBetween(2000, 2100);
    }
}

public sealed class CreateComplianceFilingCommandHandler : IRequestHandler<CreateComplianceFilingCommand, Guid>
{
    private readonly IGovernanceDbContext _db;
    private readonly ICurrentUserService _currentUser;

    public CreateComplianceFilingCommandHandler(IGovernanceDbContext db, ICurrentUserService currentUser)
    {
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Guid> Handle(CreateComplianceFilingCommand request, CancellationToken cancellationToken)
    {
        var filing = ComplianceFiling.Create(
            request.Title, request.FilingType, request.RegulatoryBody,
            request.FiscalYear, request.DueDate, _currentUser.OrganizationId,
            _currentUser.UserId, request.Notes);
        _db.ComplianceFilings.Add(filing);
        await _db.SaveChangesAsync(cancellationToken);
        return filing.Id;
    }
}

public sealed record SubmitComplianceFilingCommand(Guid FilingId, string? ReferenceNumber = null, Guid? DocumentId = null) : IRequest;

public sealed class SubmitComplianceFilingCommandHandler : IRequestHandler<SubmitComplianceFilingCommand>
{
    private readonly IGovernanceDbContext _db;
    public SubmitComplianceFilingCommandHandler(IGovernanceDbContext db) => _db = db;

    public async Task Handle(SubmitComplianceFilingCommand request, CancellationToken cancellationToken)
    {
        var filing = await _db.ComplianceFilings.FirstOrDefaultAsync(x => x.Id == request.FilingId, cancellationToken)
            ?? throw new KeyNotFoundException($"Compliance filing {request.FilingId} not found.");
        filing.MarkSubmitted(request.ReferenceNumber, request.DocumentId);
        await _db.SaveChangesAsync(cancellationToken);
    }
}

public sealed record ApproveComplianceFilingCommand(Guid FilingId, string? Notes = null) : IRequest;

public sealed class ApproveComplianceFilingCommandHandler : IRequestHandler<ApproveComplianceFilingCommand>
{
    private readonly IGovernanceDbContext _db;
    public ApproveComplianceFilingCommandHandler(IGovernanceDbContext db) => _db = db;

    public async Task Handle(ApproveComplianceFilingCommand request, CancellationToken cancellationToken)
    {
        var filing = await _db.ComplianceFilings.FirstOrDefaultAsync(x => x.Id == request.FilingId, cancellationToken)
            ?? throw new KeyNotFoundException($"Compliance filing {request.FilingId} not found.");
        filing.MarkApproved(request.Notes);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
