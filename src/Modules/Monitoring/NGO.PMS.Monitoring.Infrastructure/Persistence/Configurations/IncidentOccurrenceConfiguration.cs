using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NGO.PMS.Monitoring.Domain.Entities;

namespace NGO.PMS.Monitoring.Infrastructure.Persistence.Configurations;

public class IncidentOccurrenceConfiguration : IEntityTypeConfiguration<IncidentOccurrence>
{
    public void Configure(EntityTypeBuilder<IncidentOccurrence> builder)
    {
        builder.ToTable("incident_occurrences");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.OccurredAt).IsRequired();
        builder.HasIndex(e => e.IncidentId).HasDatabaseName("ix_incident_occurrences_incident");
    }
}
