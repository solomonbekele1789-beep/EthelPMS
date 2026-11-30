using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NGO.PMS.Assets.Domain.Entities;

namespace NGO.PMS.Assets.Infrastructure.Persistence.Configurations;

public sealed class StockTransferConfiguration : IEntityTypeConfiguration<StockTransfer>
{
    public void Configure(EntityTypeBuilder<StockTransfer> builder)
    {
        builder.ToTable("stock_transfers");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.TransferNumber)
            .IsRequired()
            .HasMaxLength(60);

        builder.Property(e => e.BatchNumber)
            .HasMaxLength(100);

        builder.Property(e => e.Quantity)
            .HasPrecision(18, 4);

        builder.Property(e => e.DeletedBy)
            .HasMaxLength(200);

        builder.HasQueryFilter(e => !e.IsDeleted);

        builder.HasOne<Warehouse>()
            .WithMany()
            .HasForeignKey(e => e.FromWarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Warehouse>()
            .WithMany()
            .HasForeignKey(e => e.ToWarehouseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<StockItem>()
            .WithMany()
            .HasForeignKey(e => e.StockItemId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.OrganizationId, e.TransferNumber })
            .IsUnique()
            .HasDatabaseName("uq_stock_transfers_org_number");
    }
}
