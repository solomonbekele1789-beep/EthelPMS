using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NGO.PMS.Travel.Domain.Entities;

namespace NGO.PMS.Travel.Infrastructure.Persistence.Configurations;

public class ExpenseSettlementConfiguration : IEntityTypeConfiguration<ExpenseSettlement>
{
    public void Configure(EntityTypeBuilder<ExpenseSettlement> builder)
    {
        builder.ToTable("expense_settlements");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.SettlementNumber)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.ActualPerDiem)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.ActualTransport)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.ActualLodging)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.OtherExpenses)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.AdvanceDeducted)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.NetPayableToEmployee)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.NetRefundableByEmployee)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.HasOne(x => x.TravelRequest)
            .WithMany()
            .HasForeignKey(x => x.TravelRequestId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.TravelAdvance)
            .WithMany()
            .HasForeignKey(x => x.TravelAdvanceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(x => x.LineItems)
            .WithOne()
            .HasForeignKey(x => x.ExpenseSettlementId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(x => x.SettlementNumber)
            .IsUnique();

        builder.HasIndex(x => x.TravelRequestId);
    }
}
