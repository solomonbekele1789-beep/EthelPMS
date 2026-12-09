using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NGO.PMS.PlatformAdmin.Domain.Entities;

namespace NGO.PMS.PlatformAdmin.Infrastructure.Persistence.Configurations;

public sealed class TrialPolicyConfiguration : IEntityTypeConfiguration<TrialPolicy>
{
    public void Configure(EntityTypeBuilder<TrialPolicy> builder)
    {
        builder.ToTable("trial_policies", "platform");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.DefaultLockMode).IsRequired().HasMaxLength(20);
        builder.Property(e => e.UpdatedBy).HasMaxLength(128);
    }
}
