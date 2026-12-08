using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NGO.PMS.Monitoring.Domain.Entities;

namespace NGO.PMS.Monitoring.Infrastructure.Persistence.Configurations;

public class AlertThresholdConfiguration : IEntityTypeConfiguration<AlertThreshold>
{
    public void Configure(EntityTypeBuilder<AlertThreshold> builder)
    {
        builder.ToTable("alert_thresholds");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.MetricName).IsRequired().HasMaxLength(100);
        builder.Property(e => e.WarningThreshold).HasPrecision(10, 2);
        builder.Property(e => e.CriticalThreshold).HasPrecision(10, 2);
        builder.HasIndex(e => e.MetricName).IsUnique()
            .HasDatabaseName("uq_alert_thresholds_metric");
    }
}
