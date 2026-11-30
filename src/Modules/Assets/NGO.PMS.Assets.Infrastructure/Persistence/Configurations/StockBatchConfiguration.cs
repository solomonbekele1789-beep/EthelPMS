using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NGO.PMS.Assets.Domain.Entities;

namespace NGO.PMS.Assets.Infrastructure.Persistence.Configurations;

public sealed class StockBatchConfiguration : IEntityTypeConfiguration<StockBatch>
{
    public void Configure(EntityTypeBuilder<StockBatch> builder)
    {
        builder.ToTable("stock_batches");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.BatchNumber)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(e => e.QuantityAvailable)
            .HasPrecision(18, 4);

        builder.Property(e => e.UnitCost)
            .HasPrecision(18, 2);

        builder.Property(e => e.CurrencyCode)
            .IsRequired()
            .HasMaxLength(3);

        builder.Property(e => e.DeletedBy)
            .HasMaxLength(200);

        builder.HasQueryFilter(e => !e.IsDeleted);

        builder.HasOne<StockItem>()
            .WithMany()
            .HasForeignKey(e => e.StockItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Warehouse>()
            .WithMany()
            .HasForeignKey(e => e.WarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.OrganizationId, e.WarehouseId, e.BatchNumber })
            .IsUnique()
            .HasDatabaseName("uq_stock_batches_org_warehouse_batch");
    }
}
