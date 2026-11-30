using NGO.PMS.Governance.Domain.Enums;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Governance.Domain.Entities;

public class GovernanceMeeting : AuditableEntity
{
    public string Title { get; private set; } = null!;
    public MeetingType MeetingType { get; private set; }
    public DateTime MeetingDate { get; private set; }
    public string? Location { get; private set; }
    public int QuorumRequired { get; private set; }
    public int AttendeesCount { get; private set; }
    public bool QuorumMet { get; private set; }
    public string? Agenda { get; private set; }
    public string? MinutesSummary { get; private set; }
    public Guid? DocumentId { get; private set; }
    public MeetingStatus Status { get; private set; }
    public Guid OrganizationId { get; set; }

    private GovernanceMeeting() { }

    public static GovernanceMeeting Create(
        string title,
        MeetingType meetingType,
        DateTime meetingDate,
        int quorumRequired,
        Guid organizationId,
        string? location = null,
        string? agenda = null)
    {
        if (quorumRequired < 1)
            throw new ArgumentOutOfRangeException(nameof(quorumRequired), "Quorum required must be at least 1.");

        return new GovernanceMeeting
        {
            Title = title.Trim(),
            MeetingType = meetingType,
            MeetingDate = DateTime.SpecifyKind(meetingDate, DateTimeKind.Utc),
            Location = location?.Trim(),
            QuorumRequired = quorumRequired,
            AttendeesCount = 0,
            QuorumMet = false,
            Agenda = agenda?.Trim(),
            Status = MeetingStatus.Scheduled,
            OrganizationId = organizationId
        };
    }

    public void RecordMinutes(int attendeesCount, string minutesSummary, Guid? documentId = null)
    {
        if (Status == MeetingStatus.Cancelled)
            throw new InvalidOperationException("Cannot record minutes for a cancelled meeting.");
        if (attendeesCount < 0)
            throw new ArgumentOutOfRangeException(nameof(attendeesCount));

        AttendeesCount = attendeesCount;
        QuorumMet = attendeesCount >= QuorumRequired;
        MinutesSummary = minutesSummary.Trim();
        DocumentId = documentId;
        Status = MeetingStatus.Completed;
    }

    public void Cancel() => Status = MeetingStatus.Cancelled;
}
