using NGO.PMS.Governance.Domain.Enums;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Governance.Domain.Entities;

public class BoardResolution : AuditableEntity
{
    public string ResolutionNumber { get; private set; } = null!;
    public Guid? MeetingId { get; private set; }
    public string Title { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public int VotesFor { get; private set; }
    public int VotesAgainst { get; private set; }
    public int VotesAbstained { get; private set; }
    public ResolutionStatus Status { get; private set; }
    public DateTime? EffectiveDate { get; private set; }
    public Guid? OwnerUserId { get; private set; }
    public Guid OrganizationId { get; set; }

    private BoardResolution() { }

    public static BoardResolution Create(
        string resolutionNumber,
        string title,
        string description,
        Guid organizationId,
        Guid? meetingId = null,
        DateTime? effectiveDate = null,
        Guid? ownerUserId = null)
    {
        return new BoardResolution
        {
            ResolutionNumber = resolutionNumber.Trim(),
            MeetingId = meetingId,
            Title = title.Trim(),
            Description = description.Trim(),
            Status = ResolutionStatus.Proposed,
            EffectiveDate = effectiveDate.HasValue ? DateTime.SpecifyKind(effectiveDate.Value, DateTimeKind.Utc) : null,
            OwnerUserId = ownerUserId,
            OrganizationId = organizationId
        };
    }

    public void RecordVote(int votesFor, int votesAgainst, int votesAbstained)
    {
        if (votesFor < 0 || votesAgainst < 0 || votesAbstained < 0)
            throw new ArgumentOutOfRangeException(nameof(votesFor), "Vote counts cannot be negative.");

        VotesFor = votesFor;
        VotesAgainst = votesAgainst;
        VotesAbstained = votesAbstained;
        Status = votesFor > votesAgainst ? ResolutionStatus.Passed : ResolutionStatus.Rejected;
    }

    public void MarkImplemented()
    {
        if (Status != ResolutionStatus.Passed)
            throw new InvalidOperationException("Only passed resolutions can be marked implemented.");
        Status = ResolutionStatus.Implemented;
    }
}
