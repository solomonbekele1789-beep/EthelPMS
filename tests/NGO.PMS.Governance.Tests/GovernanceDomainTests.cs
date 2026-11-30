using FluentAssertions;
using NGO.PMS.Governance.Domain.Entities;
using NGO.PMS.Governance.Domain.Enums;
using Xunit;

namespace NGO.PMS.Governance.Tests;

public class GovernanceDomainTests
{
    private readonly Guid _orgId = Guid.NewGuid();

    [Fact]
    public void BoardMember_DeclareCoi_SetsDeclaredFlagAndTimestamp()
    {
        var member = BoardMember.Create(
            "Abebe Bikila", BoardMemberRole.Chairperson,
            DateTime.UtcNow.AddMonths(-6), _orgId, DateTime.UtcNow.AddYears(2));

        member.ConflictOfInterestDeclared.Should().BeFalse();
        member.DeclareConflictOfInterest("Annual 2026 declaration signed");

        member.ConflictOfInterestDeclared.Should().BeTrue();
        member.CoiDeclaredAt.Should().NotBeNull();
    }

    [Fact]
    public void GovernanceMeeting_RecordMinutes_EvaluatesQuorum()
    {
        var meeting = GovernanceMeeting.Create(
            "2026 Annual General Assembly", MeetingType.AnnualGeneralAssembly,
            DateTime.UtcNow, 5, _orgId, "Addis Ababa HQ");

        meeting.RecordMinutes(7, "Approved 2026 annual budget and ACSO report.");
        meeting.QuorumMet.Should().BeTrue();
        meeting.Status.Should().Be(MeetingStatus.Completed);
    }

    [Fact]
    public void BoardResolution_RecordVote_PassesWhenMajorityInFavor()
    {
        var res = BoardResolution.Create(
            "RES-2026-01", "Approve Annual Financial Statements",
            "Board approves audited FY2026 statements for ACSO filing.", _orgId);

        res.RecordVote(6, 1, 0);
        res.Status.Should().Be(ResolutionStatus.Passed);

        res.MarkImplemented();
        res.Status.Should().Be(ResolutionStatus.Implemented);
    }

    [Fact]
    public void ComplianceFiling_SubmitAndApprove_TransitionsStatus()
    {
        var filing = ComplianceFiling.Create(
            "FY2026 ACSO Annual Activity & Financial Report",
            ComplianceFilingType.AcsoAnnualActivityReport, "ACSO",
            2026, DateTime.UtcNow.AddDays(45), _orgId);

        filing.Status.Should().Be(ComplianceStatus.Upcoming);
        filing.MarkSubmitted("ACSO-2026-9941");
        filing.Status.Should().Be(ComplianceStatus.Submitted);

        filing.MarkApproved("Accepted by ACSO");
        filing.Status.Should().Be(ComplianceStatus.Approved);
    }
}
