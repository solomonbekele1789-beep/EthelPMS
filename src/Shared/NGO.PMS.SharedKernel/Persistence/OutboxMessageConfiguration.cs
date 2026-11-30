using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NGO.PMS.SharedKernel.Outbox;

namespace NGO.PMS.SharedKernel.Persistence;

/// <summary>
/// Shared EF Core configuration for <see cref="OutboxMessage"/>.
/// Apply this in every module DbContext's OnModelCreating:
/// <code>
///     modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
/// </code>
/// Each module's HasDefaultSchema isolates the table into its own schema,
/// so the table name "outbox_messages" is safe to reuse across modules.
/// </summary>
public sealed class OutboxMessageConfiguration : IEntityTypeConfiguration<OutboxMessage>
{
    public void Configure(EntityTypeBuilder<OutboxMessage> builder)
    {
        builder.ToTable("outbox_messages");
        builder.HasKey(o => o.Id);

        builder.Property(o => o.EventType)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(o => o.Payload)
            .IsRequired();

        builder.Property(o => o.Error)
            .HasMaxLength(2000);

        // Partial index — only unprocessed messages need to be scanned by the relay job
        builder.HasIndex(o => o.ProcessedAt)
            .HasFilter("processed_at IS NULL");

        builder.HasIndex(o => new { o.OrganizationId, o.ProcessedAt })
            .HasFilter("processed_at IS NULL");
    }
}
