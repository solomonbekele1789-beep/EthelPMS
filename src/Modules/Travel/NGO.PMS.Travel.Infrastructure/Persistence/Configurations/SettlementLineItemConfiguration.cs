using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NGO.PMS.Travel.Domain.Entities;

namespace NGO.PMS.Travel.Infrastructure.Persistence.Configurations;

public class SettlementLineItemConfiguration : IEntityTypeConfiguration<SettlementLineItem>
{
    public void Configure(EntityTypeBuilder<SettlementLineItem> builder)
    {
        builder.ToTable("settlement_line_items");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Category)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(x => x.Amount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.HasIndex(x => x.ExpenseSettlementId);
    }
}
