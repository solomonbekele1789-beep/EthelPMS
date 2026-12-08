using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NGO.PMS.Monitoring.Domain.Entities;

namespace NGO.PMS.Monitoring.Infrastructure.Persistence.Configurations;

public class SystemEventConfiguration : IEntityTypeConfiguration<SystemEvent>
{
    public void Configure(EntityTypeBuilder<SystemEvent> builder)
    {
        builder.ToTable("system_events");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Fingerprint).IsRequired().HasMaxLength(32);
        builder.Property(e => e.EventCategory).HasConversion<string>().HasMaxLength(50);
        builder.Property(e => e.Severity).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.TraceId).HasMaxLength(32);
        builder.Property(e => e.SpanId).HasMaxLength(16);
        builder.Property(e => e.Module).IsRequired().HasMaxLength(100);
        builder.Property(e => e.Endpoint).HasMaxLength(500);
        builder.Property(e => e.ExceptionType).HasMaxLength(500);
        builder.Property(e => e.ErrorCode).HasMaxLength(100);
        builder.Property(e => e.ErrorMessage).IsRequired();
        builder.Property(e => e.OccurredAt).IsRequired();

        builder.HasIndex(e => new { e.Fingerprint, e.IsProcessed })
            .HasFilter("is_processed = false")
            .HasDatabaseName("ix_system_events_fingerprint_unprocessed");

        builder.HasIndex(e => e.OccurredAt)
            .HasDatabaseName("ix_system_events_occurred_at");

        builder.HasIndex(e => e.TenantId)
            .HasFilter("tenant_id IS NOT NULL")
            .HasDatabaseName("ix_system_events_tenant_id");
    }
}
