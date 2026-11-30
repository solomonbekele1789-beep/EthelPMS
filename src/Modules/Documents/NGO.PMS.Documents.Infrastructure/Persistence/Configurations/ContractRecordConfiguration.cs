using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NGO.PMS.Documents.Domain.Entities;

namespace NGO.PMS.Documents.Infrastructure.Persistence.Configurations;

public sealed class ContractRecordConfiguration : IEntityTypeConfiguration<ContractRecord>
{
    public void Configure(EntityTypeBuilder<ContractRecord> builder)
    {
        builder.ToTable("contract_records");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.ContractNumber)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(e => e.Title)
            .IsRequired()
            .HasMaxLength(300);

        builder.Property(e => e.CounterpartyName)
            .IsRequired()
            .HasMaxLength(300);

        builder.Property(e => e.CurrencyCode)
            .HasMaxLength(3);

        builder.Property(e => e.Status)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(e => e.ContractValue)
            .HasPrecision(18, 2);

        builder.Property(e => e.DeletedBy)
            .HasMaxLength(200);

        builder.HasQueryFilter(e => !e.IsDeleted);

        builder.HasIndex(e => new { e.OrganizationId, e.ContractNumber })
            .IsUnique()
            .HasDatabaseName("uq_contract_records_org_number");

        builder.HasIndex(e => new { e.OrganizationId, e.EndDate })
            .HasDatabaseName("ix_contract_records_org_enddate");
    }
}
