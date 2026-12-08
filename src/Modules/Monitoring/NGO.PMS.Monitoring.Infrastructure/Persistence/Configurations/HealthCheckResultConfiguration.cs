using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NGO.PMS.Monitoring.Domain.Entities;

namespace NGO.PMS.Monitoring.Infrastructure.Persistence.Configurations;

public class HealthCheckResultConfiguration : IEntityTypeConfiguration<HealthCheckResult>
{
    public void Configure(EntityTypeBuilder<HealthCheckResult> builder)
    {
        builder.ToTable("health_check_results");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.CheckName).IsRequired().HasMaxLength(100);
        builder.Property(e => e.CheckType).HasConversion<string>().HasMaxLength(50);
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.PreviousStatus).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.Description).HasMaxLength(1000);
        builder.HasIndex(e => new { e.CheckName, e.CheckedAt })
            .HasDatabaseName("ix_health_check_name_checked");
    }
}
