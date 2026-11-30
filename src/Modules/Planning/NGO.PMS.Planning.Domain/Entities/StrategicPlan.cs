using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Planning.Domain.Entities;

public class StrategicPlan : AuditableEntity
{
    public string Title { get; private set; } = string.Empty;
    public int StartYear { get; private set; }
    public int EndYear { get; private set; }
    public string? Vision { get; private set; }
    public string? Mission { get; private set; }
    public string Status { get; private set; } = "Draft";
    public Guid OrganizationId { get; private set; }

    public List<StrategicObjective> Objectives { get; private set; } = new();

    private StrategicPlan() { }

    public static StrategicPlan Create(
        string title,
        int startYear,
        int endYear,
        Guid organizationId,
        string? vision = null,
        string? mission = null)
    {
        return new StrategicPlan
        {
            Id = Guid.NewGuid(),
            Title = title,
            StartYear = startYear,
            EndYear = endYear,
            Vision = vision,
            Mission = mission,
            Status = "Draft",
            OrganizationId = organizationId
        };
    }

    public void Update(string title, string? vision, string? mission)
    {
        Title = title;
        Vision = vision;
        Mission = mission;
    }

    public void Activate()
    {
        Status = "Active";
    }

    public void Close()
    {
        Status = "Closed";
    }
}

public class StrategicObjective : BaseEntity
{
    public Guid StrategicPlanId { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public string? TargetKpi { get; private set; }
    public decimal? BaselineValue { get; private set; }
    public decimal? TargetValue { get; private set; }
    public decimal? CurrentValue { get; private set; }
    public Guid? ProgrammeId { get; private set; }
    public Guid OrganizationId { get; private set; }

    private StrategicObjective() { }

    public static StrategicObjective Create(
        Guid strategicPlanId,
        string code,
        string title,
        Guid organizationId,
        string? description = null,
        string? targetKpi = null,
        decimal? baselineValue = null,
        decimal? targetValue = null,
        Guid? programmeId = null)
    {
        return new StrategicObjective
        {
            Id = Guid.NewGuid(),
            StrategicPlanId = strategicPlanId,
            Code = code,
            Title = title,
            Description = description,
            TargetKpi = targetKpi,
            BaselineValue = baselineValue,
            TargetValue = targetValue,
            CurrentValue = baselineValue,
            ProgrammeId = programmeId,
            OrganizationId = organizationId
        };
    }

    public void UpdateProgress(decimal currentValue)
    {
        CurrentValue = currentValue;
    }
}
