using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Travel.Domain.Entities;

public class MissionReport : AuditableEntity
{
    public Guid TravelRequestId { get; private set; }
    public Guid SubmittedByUserId { get; private set; }
    public DateTime SubmittedAt { get; private set; }
    public string ExecutiveSummary { get; private set; } = string.Empty;
    public string KeyActivitiesCompleted { get; private set; } = string.Empty;
    public string ChallengesAndRisks { get; private set; } = string.Empty;
    public string FollowUpActions { get; private set; } = string.Empty;
    public Guid? AttachmentDocumentId { get; private set; }
    public Guid OrganizationId { get; private set; }

    public TravelRequest? TravelRequest { get; private set; }

    private MissionReport() { }

    public static MissionReport Create(
        Guid travelRequestId,
        Guid submittedByUserId,
        string executiveSummary,
        string keyActivitiesCompleted,
        string challengesAndRisks,
        string followUpActions,
        Guid? attachmentDocumentId,
        Guid organizationId)
    {
        var report = new MissionReport
        {
            Id = Guid.NewGuid(),
            TravelRequestId = travelRequestId,
            SubmittedByUserId = submittedByUserId,
            SubmittedAt = DateTime.UtcNow,
            ExecutiveSummary = executiveSummary,
            KeyActivitiesCompleted = keyActivitiesCompleted,
            ChallengesAndRisks = challengesAndRisks,
            FollowUpActions = followUpActions,
            AttachmentDocumentId = attachmentDocumentId,
            OrganizationId = organizationId
        };

        return report;
    }

    public void Update(
        string executiveSummary,
        string keyActivitiesCompleted,
        string challengesAndRisks,
        string followUpActions,
        Guid? attachmentDocumentId)
    {
        ExecutiveSummary = executiveSummary;
        KeyActivitiesCompleted = keyActivitiesCompleted;
        ChallengesAndRisks = challengesAndRisks;
        FollowUpActions = followUpActions;
        AttachmentDocumentId = attachmentDocumentId;
    }
}
