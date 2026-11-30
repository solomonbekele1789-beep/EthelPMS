using NGO.PMS.Governance.Domain.Enums;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Governance.Domain.Entities;

public class OrganizationalPolicy : AuditableEntity
{
    public string PolicyCode { get; private set; } = null!;
    public string Title { get; private set; } = null!;
    public string Category { get; private set; } = null!;
    public string Version { get; private set; } = "1.0";
    public DateTime EffectiveDate { get; private set; }
    public DateTime? NextReviewDate { get; private set; }
    public PolicyStatus Status { get; private set; }
    public Guid? DocumentId { get; private set; }
    public string? Summary { get; private set; }
    public Guid OrganizationId { get; set; }

    private OrganizationalPolicy() { }

    public static OrganizationalPolicy Create(
        string policyCode,
        string title,
        string category,
        string version,
        DateTime effectiveDate,
        Guid organizationId,
        DateTime? nextReviewDate = null,
        string? summary = null,
        Guid? documentId = null)
    {
        return new OrganizationalPolicy
        {
            PolicyCode = policyCode.Trim(),
            Title = title.Trim(),
            Category = category.Trim(),
            Version = string.IsNullOrWhiteSpace(version) ? "1.0" : version.Trim(),
            EffectiveDate = DateTime.SpecifyKind(effectiveDate, DateTimeKind.Utc),
            NextReviewDate = nextReviewDate.HasValue ? DateTime.SpecifyKind(nextReviewDate.Value, DateTimeKind.Utc) : null,
            Status = PolicyStatus.Draft,
            DocumentId = documentId,
            Summary = summary?.Trim(),
            OrganizationId = organizationId
        };
    }

    public void Approve() => Status = PolicyStatus.Active;
    public void MarkUnderReview() => Status = PolicyStatus.UnderReview;
    public void Archive() => Status = PolicyStatus.Archived;
}
