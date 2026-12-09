using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NGO.PMS.PlatformAdmin.Domain.Entities;

namespace NGO.PMS.PlatformAdmin.Infrastructure.Persistence.Configurations;

public sealed class TenantActivationKeyConfiguration : IEntityTypeConfiguration<TenantActivationKey>
{
    public void Configure(EntityTypeBuilder<TenantActivationKey> builder)
    {
        builder.ToTable("tenant_activation_keys", "platform");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.KeySalt).IsRequired().HasMaxLength(64);
        builder.Property(e => e.KeyHash).IsRequired().HasMaxLength(128);
        builder.Property(e => e.IssuedToEmail).IsRequired().HasMaxLength(256);
        builder.Property(e => e.BrevoMessageId).HasMaxLength(128);
        builder.Property(e => e.ConsumedIp).HasMaxLength(45);
    }
}
