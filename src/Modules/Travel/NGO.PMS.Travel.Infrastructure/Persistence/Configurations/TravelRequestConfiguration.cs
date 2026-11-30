using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NGO.PMS.Travel.Domain.Entities;

namespace NGO.PMS.Travel.Infrastructure.Persistence.Configurations;

public class TravelRequestConfiguration : IEntityTypeConfiguration<TravelRequest>
{
    public void Configure(EntityTypeBuilder<TravelRequest> builder)
    {
        builder.ToTable("travel_requests");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.RequestNumber)
            .HasMaxLength(50)
            .IsRequired();

        builder.Property(x => x.Origin)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Destination)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.Purpose)
            .HasMaxLength(1000)
            .IsRequired();

        builder.Property(x => x.EstimatedPerDiem)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.EstimatedTransportCost)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.RequestedAdvanceAmount)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.CurrencyCode)
            .HasMaxLength(3)
            .IsRequired();

        builder.Property(x => x.RejectionReason)
            .HasMaxLength(500);

        builder.HasIndex(x => x.RequestNumber)
            .IsUnique();

        builder.HasIndex(x => x.EmployeeId);
        builder.HasIndex(x => x.Status);
    }
}
