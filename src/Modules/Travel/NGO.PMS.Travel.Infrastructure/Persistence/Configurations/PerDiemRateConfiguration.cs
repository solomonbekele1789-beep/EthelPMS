using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NGO.PMS.Travel.Domain.Entities;

namespace NGO.PMS.Travel.Infrastructure.Persistence.Configurations;

public class PerDiemRateConfiguration : IEntityTypeConfiguration<PerDiemRate>
{
    public void Configure(EntityTypeBuilder<PerDiemRate> builder)
    {
        builder.ToTable("per_diem_rates");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Code)
            .HasMaxLength(20)
            .IsRequired();

        builder.Property(x => x.LocationName)
            .HasMaxLength(200)
            .IsRequired();

        builder.Property(x => x.DailyLodgingRate)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.DailyMealRate)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.DailyIncidentalRate)
            .HasPrecision(18, 2)
            .IsRequired();

        builder.Property(x => x.CurrencyCode)
            .HasMaxLength(3)
            .IsRequired();

        builder.HasIndex(x => new { x.Code, x.OrganizationId })
            .IsUnique();
    }
}
