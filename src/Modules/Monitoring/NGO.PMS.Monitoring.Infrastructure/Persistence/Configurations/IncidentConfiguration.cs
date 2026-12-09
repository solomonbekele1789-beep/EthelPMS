using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NGO.PMS.Monitoring.Domain.Entities;

namespace NGO.PMS.Monitoring.Infrastructure.Persistence.Configurations;

public class IncidentConfiguration : IEntityTypeConfiguration<Incident>
{
    public void Configure(EntityTypeBuilder<Incident> builder)
    {
        builder.ToTable("incidents");
        builder.HasKey(e => e.Id);
        builder.Ignore(e => e.DomainEvents);

        builder.Property(e => e.IncidentNumber)
            .HasDefaultValueSql("nextval('monitoring.incident_number_seq')")
            .ValueGeneratedOnAdd();

        builder.Property(e => e.Title).IsRequired().HasMaxLength(500);
        builder.Property(e => e.Scope).HasConversion<string>().HasMaxLength(30);
        builder.Property(e => e.Severity).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(30);
        builder.Property(e => e.Category).IsRequired().HasMaxLength(50);
        builder.Property(e => e.AffectedModule).HasMaxLength(100);
        builder.Property(e => e.AffectedEndpoint).HasMaxLength(500);
        builder.Property(e => e.PrimaryErrorCode).HasMaxLength(100);
        builder.Property(e => e.PrimaryExceptionType).HasMaxLength(500);
        builder.Property(e => e.Fingerprint).IsRequired().HasMaxLength(32);

        builder.HasMany(e => e.Occurrences)
            .WithOne()
            .HasForeignKey(o => o.IncidentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(e => e.Notes)
            .WithOne()
            .HasForeignKey(n => n.IncidentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => e.IncidentNumber).IsUnique()
            .HasDatabaseName("uq_incidents_number");
        builder.HasIndex(e => e.Fingerprint)
            .HasDatabaseName("ix_incidents_fingerprint");
        builder.HasIndex(e => new { e.Status, e.Severity })
            .HasDatabaseName("ix_incidents_status_severity");
        builder.HasIndex(e => e.LastOccurrenceAt)
            .HasDatabaseName("ix_incidents_last_occurrence");
    }
}
