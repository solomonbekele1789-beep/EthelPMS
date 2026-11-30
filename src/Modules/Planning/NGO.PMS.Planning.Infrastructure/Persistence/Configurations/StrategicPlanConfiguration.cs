using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NGO.PMS.Planning.Domain.Entities;

namespace NGO.PMS.Planning.Infrastructure.Persistence.Configurations;

public class StrategicPlanConfiguration : IEntityTypeConfiguration<StrategicPlan>
{
    public void Configure(EntityTypeBuilder<StrategicPlan> builder)
    {
        builder.ToTable("strategic_plans");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Vision)
            .HasMaxLength(2000);

        builder.Property(x => x.Mission)
            .HasMaxLength(2000);

        builder.Property(x => x.Status)
            .HasMaxLength(50)
            .IsRequired();

        builder.HasMany(x => x.Objectives)
            .WithOne()
            .HasForeignKey(x => x.StrategicPlanId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => new { x.StartYear, x.EndYear, x.OrganizationId });
    }
}

public class StrategicObjectiveConfiguration : IEntityTypeConfiguration<StrategicObjective>
{
    public void Configure(EntityTypeBuilder<StrategicObjective> builder)
    {
        builder.ToTable("strategic_objectives");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.Title)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasMaxLength(1000);

        builder.Property(x => x.TargetKpi)
            .HasMaxLength(200);

        builder.Property(x => x.BaselineValue)
            .HasPrecision(18, 2);

        builder.Property(x => x.TargetValue)
            .HasPrecision(18, 2);

        builder.Property(x => x.CurrentValue)
            .HasPrecision(18, 2);

        builder.HasIndex(x => x.StrategicPlanId);
        builder.HasIndex(x => x.ProgrammeId);
    }
}
