using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NGO.PMS.Travel.Domain.Entities;

namespace NGO.PMS.Travel.Infrastructure.Persistence.Configurations;

public class TravelAdvanceConfiguration : IEntityTypeConfiguration<TravelAdvance>
{
    public void Configure(EntityTypeBuilder<TravelAdvance> builder)
    {
        builder.ToTable("travel_advances");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.AdvanceNumber)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.AmountIssued)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.CurrencyCode)
            .HasMaxLength(3)
            .IsRequired();

        builder.HasOne(x => x.TravelRequest)
            .WithMany()
            .HasForeignKey(x => x.TravelRequestId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.AdvanceNumber)
            .IsUnique();

        builder.HasIndex(x => x.TravelRequestId);
    }
}
