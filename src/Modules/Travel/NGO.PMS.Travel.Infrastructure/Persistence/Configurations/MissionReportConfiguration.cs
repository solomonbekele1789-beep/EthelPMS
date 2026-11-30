using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NGO.PMS.Travel.Domain.Entities;

namespace NGO.PMS.Travel.Infrastructure.Persistence.Configurations;

public class MissionReportConfiguration : IEntityTypeConfiguration<MissionReport>
{
    public void Configure(EntityTypeBuilder<MissionReport> builder)
    {
        builder.ToTable("mission_reports");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.ExecutiveSummary)
            .HasMaxLength(2000)
            .IsRequired();

        builder.Property(x => x.KeyActivitiesCompleted)
            .HasMaxLength(2000)
            .IsRequired();

        builder.Property(x => x.ChallengesAndRisks)
            .HasMaxLength(2000)
            .IsRequired();

        builder.Property(x => x.FollowUpActions)
            .HasMaxLength(2000)
            .IsRequired();

        builder.HasOne(x => x.TravelRequest)
            .WithMany()
            .HasForeignKey(x => x.TravelRequestId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.TravelRequestId);
    }
}
