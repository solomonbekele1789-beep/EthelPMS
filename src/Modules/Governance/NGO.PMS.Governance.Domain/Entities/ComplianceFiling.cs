using NGO.PMS.Governance.Domain.Enums;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Governance.Domain.Entities;

public class ComplianceFiling : AuditableEntity
{
    public string Title { get; private set; } = null!;
    public ComplianceFilingType FilingType { get; private set; }
    public string RegulatoryBody { get; private set; } = "ACSO";
    public int FiscalYear { get; private set; }
    public DateTime DueDate { get; private set; }
    public DateTime? SubmittedDate { get; private set; }
    public string? ReferenceNumber { get; private set; }
    public ComplianceStatus Status { get; private set; }
    public Guid? ResponsibleUserId { get; private set; }
    public Guid? DocumentId { get; private set; }
    public string? Notes { get; private set; }
    public Guid OrganizationId { get; set; }

    private ComplianceFiling() { }

    public static ComplianceFiling Create(
        string title,
        ComplianceFilingType filingType,
        string regulatoryBody,
        int fiscalYear,
        DateTime dueDate,
        Guid organizationId,
        Guid? responsibleUserId = null,
        string? notes = null)
    {
        return new ComplianceFiling
        {
            Title = title.Trim(),
            FilingType = filingType,
            RegulatoryBody = string.IsNullOrWhiteSpace(regulatoryBody) ? "ACSO" : regulatoryBody.Trim(),
            FiscalYear = fiscalYear,
            DueDate = DateTime.SpecifyKind(dueDate, DateTimeKind.Utc),
            Status = dueDate.Date < DateTime.UtcNow.Date ? ComplianceStatus.Overdue : ComplianceStatus.Upcoming,
            ResponsibleUserId = responsibleUserId,
            Notes = notes?.Trim(),
            OrganizationId = organizationId
        };
    }

    public void MarkSubmitted(string? referenceNumber = null, Guid? documentId = null)
    {
        SubmittedDate = DateTime.UtcNow;
        ReferenceNumber = referenceNumber?.Trim();
        DocumentId = documentId;
        Status = ComplianceStatus.Submitted;
    }

    public void MarkApproved(string? notes = null)
    {
        if (Status != ComplianceStatus.Submitted)
            throw new InvalidOperationException("Compliance filing must be submitted before approval.");
        if (!string.IsNullOrWhiteSpace(notes))
            Notes = notes.Trim();
        Status = ComplianceStatus.Approved;
    }
}
