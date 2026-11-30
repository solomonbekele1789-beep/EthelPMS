using NGO.PMS.Governance.Domain.Enums;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Governance.Domain.Entities;

public class BoardMember : AuditableEntity
{
    public string FullName { get; private set; } = null!;
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public BoardMemberRole Role { get; private set; }
    public DateTime TermStartDate { get; private set; }
    public DateTime? TermEndDate { get; private set; }
    public bool ConflictOfInterestDeclared { get; private set; }
    public DateTime? CoiDeclaredAt { get; private set; }
    public bool IsActive { get; private set; }
    public string? Notes { get; private set; }
    public Guid OrganizationId { get; set; }

    private BoardMember() { }

    public static BoardMember Create(
        string fullName,
        BoardMemberRole role,
        DateTime termStartDate,
        Guid organizationId,
        DateTime? termEndDate = null,
        string? email = null,
        string? phone = null,
        string? notes = null)
    {
        if (termEndDate.HasValue && termEndDate.Value < termStartDate)
            throw new ArgumentException("Term end date cannot precede term start date.", nameof(termEndDate));

        return new BoardMember
        {
            FullName = fullName.Trim(),
            Email = email?.Trim(),
            Phone = phone?.Trim(),
            Role = role,
            TermStartDate = DateTime.SpecifyKind(termStartDate, DateTimeKind.Utc),
            TermEndDate = termEndDate.HasValue ? DateTime.SpecifyKind(termEndDate.Value, DateTimeKind.Utc) : null,
            ConflictOfInterestDeclared = false,
            IsActive = true,
            Notes = notes?.Trim(),
            OrganizationId = organizationId
        };
    }

    public void DeclareConflictOfInterest(string? notes = null)
    {
        ConflictOfInterestDeclared = true;
        CoiDeclaredAt = DateTime.UtcNow;
        if (!string.IsNullOrWhiteSpace(notes))
            Notes = notes.Trim();
    }

    public void Deactivate() => IsActive = false;
}
