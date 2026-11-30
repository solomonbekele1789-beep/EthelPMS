using NGO.PMS.Projects.Domain.Enums;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Projects.Domain.Entities;

public class Programme : AuditableEntity
{
    public string Code { get; private set; } = string.Empty;
    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public string Sector { get; private set; } = string.Empty;
    public DateTime StartDate { get; private set; }
    public DateTime? EndDate { get; private set; }
    public decimal TotalBudgetTarget { get; private set; }
    public string CurrencyCode { get; private set; } = "ETB";
    public Guid? ProgrammeManagerId { get; private set; }
    public ProjectStatus Status { get; private set; }
    public Guid OrganizationId { get; private set; }

    private Programme() { }

    public static Programme Create(
        string code,
        string name,
        string sector,
        DateTime startDate,
        decimal totalBudgetTarget,
        string currencyCode,
        Guid organizationId,
        string? description = null,
        DateTime? endDate = null,
        Guid? programmeManagerId = null)
    {
        return new Programme
        {
            Id = Guid.NewGuid(),
            Code = code,
            Name = name,
            Description = description,
            Sector = sector,
            StartDate = startDate,
            EndDate = endDate,
            TotalBudgetTarget = totalBudgetTarget,
            CurrencyCode = currencyCode,
            ProgrammeManagerId = programmeManagerId,
            Status = ProjectStatus.Approved,
            OrganizationId = organizationId
        };
    }

    public void Update(string name, string? description, string sector, decimal totalBudgetTarget, Guid? programmeManagerId)
    {
        Name = name;
        Description = description;
        Sector = sector;
        TotalBudgetTarget = totalBudgetTarget;
        ProgrammeManagerId = programmeManagerId;
    }

    public void Close()
    {
        if (EndDate.HasValue && EndDate.Value <= DateTime.UtcNow)
            throw new InvalidOperationException("Programme is already closed.");

        Status = ProjectStatus.Rejected;
        EndDate = DateTime.UtcNow;
    }
}
