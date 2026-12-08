using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NGO.PMS.Monitoring.Domain.Entities;

namespace NGO.PMS.Monitoring.Infrastructure.Persistence.Configurations;

public class IncidentNoteConfiguration : IEntityTypeConfiguration<IncidentNote>
{
    public void Configure(EntityTypeBuilder<IncidentNote> builder)
    {
        builder.ToTable("incident_notes");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Content).IsRequired();
        builder.Property(e => e.CreatedBy).IsRequired().HasMaxLength(200);
        builder.HasIndex(e => e.IncidentId).HasDatabaseName("ix_incident_notes_incident");
    }
}
