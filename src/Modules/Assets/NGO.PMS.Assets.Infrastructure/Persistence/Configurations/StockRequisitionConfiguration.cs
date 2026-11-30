using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NGO.PMS.Assets.Domain.Entities;

namespace NGO.PMS.Assets.Infrastructure.Persistence.Configurations;

public sealed class StockRequisitionConfiguration : IEntityTypeConfiguration<StockRequisition>
{
    public void Configure(EntityTypeBuilder<StockRequisition> builder)
    {
        builder.ToTable("stock_requisitions");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.RequisitionNumber)
            .IsRequired()
            .HasMaxLength(60);

        builder.Property(e => e.DeletedBy)
            .HasMaxLength(200);

        builder.HasQueryFilter(e => !e.IsDeleted);

        builder.HasOne<Warehouse>()
            .WithMany()
            .HasForeignKey(e => e.WarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(e => e.Lines)
            .WithOne()
            .HasForeignKey(e => e.StockRequisitionId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(e => new { e.OrganizationId, e.RequisitionNumber })
            .IsUnique()
            .HasDatabaseName("uq_stock_requisitions_org_number");
    }
}

public sealed class StockRequisitionLineConfiguration : IEntityTypeConfiguration<StockRequisitionLine>
{
    public void Configure(EntityTypeBuilder<StockRequisitionLine> builder)
    {
        builder.ToTable("stock_requisition_lines");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.RequestedQty)
            .HasPrecision(18, 4);

        builder.Property(e => e.IssuedQty)
            .HasPrecision(18, 4);

        builder.HasOne<StockItem>()
            .WithMany()
            .HasForeignKey(e => e.StockItemId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
