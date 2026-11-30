using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NGO.PMS.FundAccounting.Domain.Entities;

namespace NGO.PMS.FundAccounting.Infrastructure.Persistence.Configurations;

public sealed class PayableBillConfiguration : IEntityTypeConfiguration<PayableBill>
{
    public void Configure(EntityTypeBuilder<PayableBill> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.BillNumber).IsRequired().HasMaxLength(60);
        builder.Property(x => x.VendorName).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.PaidAmount).HasPrecision(18, 2);
        builder.Property(x => x.CurrencyCode).IsRequired().HasMaxLength(3);
        builder.Property(x => x.Description).IsRequired().HasMaxLength(500);
        builder.HasIndex(x => new { x.OrganizationId, x.BillNumber }).IsUnique();
    }
}

public sealed class ReceivableInvoiceConfiguration : IEntityTypeConfiguration<ReceivableInvoice>
{
    public void Configure(EntityTypeBuilder<ReceivableInvoice> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.InvoiceNumber).IsRequired().HasMaxLength(60);
        builder.Property(x => x.PayerName).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Amount).HasPrecision(18, 2);
        builder.Property(x => x.ReceivedAmount).HasPrecision(18, 2);
        builder.Property(x => x.CurrencyCode).IsRequired().HasMaxLength(3);
        builder.Property(x => x.Description).IsRequired().HasMaxLength(500);
        builder.HasIndex(x => new { x.OrganizationId, x.InvoiceNumber }).IsUnique();
    }
}
