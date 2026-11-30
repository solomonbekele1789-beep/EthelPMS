using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NGO.PMS.Administration.Domain.Entities;

namespace NGO.PMS.Administration.Infrastructure.Persistence.Configurations;

public sealed class OfficeFacilityConfiguration : IEntityTypeConfiguration<OfficeFacility>
{
    public void Configure(EntityTypeBuilder<OfficeFacility> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).IsRequired().HasMaxLength(40);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Address).IsRequired().HasMaxLength(300);
        builder.Property(x => x.MonthlyLeaseCost).HasPrecision(18, 2);
        builder.Property(x => x.CurrencyCode).IsRequired().HasMaxLength(3);
        builder.HasIndex(x => new { x.OrganizationId, x.Code }).IsUnique();
    }
}

public sealed class OfficeSupplyItemConfiguration : IEntityTypeConfiguration<OfficeSupplyItem>
{
    public void Configure(EntityTypeBuilder<OfficeSupplyItem> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Sku).IsRequired().HasMaxLength(50);
        builder.Property(x => x.Name).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Category).IsRequired().HasMaxLength(100);
        builder.Property(x => x.UnitOfMeasure).IsRequired().HasMaxLength(40);
        builder.Property(x => x.QuantityOnHand).HasPrecision(18, 2);
        builder.Property(x => x.ReorderLevel).HasPrecision(18, 2);
        builder.HasIndex(x => new { x.OrganizationId, x.Sku }).IsUnique();
    }
}

public sealed class AdminServiceRequestConfiguration : IEntityTypeConfiguration<AdminServiceRequest>
{
    public void Configure(EntityTypeBuilder<AdminServiceRequest> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.RequestNumber).IsRequired().HasMaxLength(60);
        builder.Property(x => x.Subject).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Description).IsRequired().HasMaxLength(1500);
        builder.Property(x => x.ResolutionNotes).HasMaxLength(1000);
        builder.HasIndex(x => new { x.OrganizationId, x.RequestNumber }).IsUnique();
    }
}
