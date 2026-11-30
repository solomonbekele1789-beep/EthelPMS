using NGO.PMS.Governance.Domain.Enums;

namespace NGO.PMS.Governance.Application.DTOs;

public sealed record BoardMemberDto(
    Guid Id,
    string FullName,
    string? Email,
    string? Phone,
    BoardMemberRole Role,
    DateTime TermStartDate,
    DateTime? TermEndDate,
    bool ConflictOfInterestDeclared,
    DateTime? CoiDeclaredAt,
    bool IsActive,
    string? Notes);

public sealed record GovernanceMeetingDto(
    Guid Id,
    string Title,
    MeetingType MeetingType,
    DateTime MeetingDate,
    string? Location,
    int QuorumRequired,
    int AttendeesCount,
    bool QuorumMet,
    string? Agenda,
    string? MinutesSummary,
    MeetingStatus Status);

public sealed record BoardResolutionDto(
    Guid Id,
    string ResolutionNumber,
    Guid? MeetingId,
    string Title,
    string Description,
    int VotesFor,
    int VotesAgainst,
    int VotesAbstained,
    ResolutionStatus Status,
    DateTime? EffectiveDate);

public sealed record OrganizationalPolicyDto(
    Guid Id,
    string PolicyCode,
    string Title,
    string Category,
    string Version,
    DateTime EffectiveDate,
    DateTime? NextReviewDate,
    PolicyStatus Status,
    string? Summary);

public sealed record ComplianceFilingDto(
    Guid Id,
    string Title,
    ComplianceFilingType FilingType,
    string RegulatoryBody,
    int FiscalYear,
    DateTime DueDate,
    DateTime? SubmittedDate,
    string? ReferenceNumber,
    ComplianceStatus Status,
    string? Notes);

public sealed record GovernanceSummaryDto(
    int ActiveBoardMembers,
    int ScheduledMeetings,
    int PassedResolutions,
    int ActivePolicies,
    int UpcomingFilings,
    int OverdueFilings);
