using NGO.PMS.FieldOps.Domain.Enums;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.FieldOps.Domain.Entities;

public class FieldReport : AuditableEntity
{
    public Guid? FieldVisitId { get; private set; }
    public Guid ProjectId { get; private set; }
    public Guid ReportedByUserId { get; private set; }
    public DateTime ReportDate { get; private set; }
    public int BeneficiariesReached { get; private set; }
    public string ActivitiesObserved { get; private set; } = string.Empty;
    public string? Challenges { get; private set; }
    public string? ImmediateActions { get; private set; }
    public string? PhotoDocumentIdsJson { get; private set; }
    public FieldReportStatus Status { get; private set; }
    public Guid? ReviewedBy { get; private set; }
    public DateTime? ReviewedAt { get; private set; }
    public Guid OrganizationId { get; private set; }

    private FieldReport() { }

    public static FieldReport Create(
        Guid projectId,
        Guid reportedByUserId,
        DateTime reportDate,
        int beneficiariesReached,
        string activitiesObserved,
        Guid organizationId,
        Guid? fieldVisitId = null,
        string? challenges = null,
        string? immediateActions = null,
        string? photoDocumentIdsJson = null)
    {
        return new FieldReport
        {
            Id = Guid.NewGuid(),
            FieldVisitId = fieldVisitId,
            ProjectId = projectId,
            ReportedByUserId = reportedByUserId,
            ReportDate = reportDate,
            BeneficiariesReached = beneficiariesReached,
            ActivitiesObserved = activitiesObserved,
            Challenges = challenges,
            ImmediateActions = immediateActions,
            PhotoDocumentIdsJson = photoDocumentIdsJson,
            Status = FieldReportStatus.Draft,
            OrganizationId = organizationId
        };
    }

    public void Submit()
    {
        if (Status != FieldReportStatus.Draft)
            throw new InvalidOperationException("Only draft reports can be submitted.");

        Status = FieldReportStatus.Submitted;
    }

    public void Review(Guid reviewerId)
    {
        if (Status != FieldReportStatus.Submitted)
            throw new InvalidOperationException("Only submitted reports can be reviewed.");

        Status = FieldReportStatus.Reviewed;
        ReviewedBy = reviewerId;
        ReviewedAt = DateTime.UtcNow;
    }

    public void Update(
        int beneficiariesReached,
        string activitiesObserved,
        string? challenges,
        string? immediateActions,
        string? photoDocumentIdsJson)
    {
        if (Status != FieldReportStatus.Draft)
            throw new InvalidOperationException("Only draft reports can be updated.");

        BeneficiariesReached = beneficiariesReached;
        ActivitiesObserved = activitiesObserved;
        Challenges = challenges;
        ImmediateActions = immediateActions;
        PhotoDocumentIdsJson = photoDocumentIdsJson;
    }
}
