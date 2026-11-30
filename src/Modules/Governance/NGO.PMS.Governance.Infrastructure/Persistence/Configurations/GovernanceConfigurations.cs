using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NGO.PMS.Governance.Domain.Entities;

namespace NGO.PMS.Governance.Infrastructure.Persistence.Configurations;

public sealed class BoardMemberConfiguration : IEntityTypeConfiguration<BoardMember>
{
    public void Configure(EntityTypeBuilder<BoardMember> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FullName).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Email).HasMaxLength(200);
        builder.Property(x => x.Phone).HasMaxLength(50);
        builder.Property(x => x.Notes).HasMaxLength(1000);
    }
}

public sealed class GovernanceMeetingConfiguration : IEntityTypeConfiguration<GovernanceMeeting>
{
    public void Configure(EntityTypeBuilder<GovernanceMeeting> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(250);
        builder.Property(x => x.Location).HasMaxLength(250);
        builder.Property(x => x.Agenda).HasMaxLength(2000);
        builder.Property(x => x.MinutesSummary).HasMaxLength(4000);
    }
}

public sealed class BoardResolutionConfiguration : IEntityTypeConfiguration<BoardResolution>
{
    public void Configure(EntityTypeBuilder<BoardResolution> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ResolutionNumber).IsRequired().HasMaxLength(60);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(250);
        builder.Property(x => x.Description).IsRequired().HasMaxLength(2000);
        builder.HasIndex(x => new { x.OrganizationId, x.ResolutionNumber }).IsUnique();
    }
}

public sealed class OrganizationalPolicyConfiguration : IEntityTypeConfiguration<OrganizationalPolicy>
{
    public void Configure(EntityTypeBuilder<OrganizationalPolicy> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.PolicyCode).IsRequired().HasMaxLength(50);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(250);
        builder.Property(x => x.Category).IsRequired().HasMaxLength(100);
        builder.Property(x => x.Version).IsRequired().HasMaxLength(30);
        builder.Property(x => x.Summary).HasMaxLength(2000);
        builder.HasIndex(x => new { x.OrganizationId, x.PolicyCode, x.Version }).IsUnique();
    }
}

public sealed class ComplianceFilingConfiguration : IEntityTypeConfiguration<ComplianceFiling>
{
    public void Configure(EntityTypeBuilder<ComplianceFiling> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(250);
        builder.Property(x => x.RegulatoryBody).IsRequired().HasMaxLength(120);
        builder.Property(x => x.ReferenceNumber).HasMaxLength(100);
        builder.Property(x => x.Notes).HasMaxLength(1000);
        builder.HasIndex(x => new { x.OrganizationId, x.FiscalYear, x.DueDate });
    }
}

public sealed class ActionItemConfiguration : IEntityTypeConfiguration<ActionItem>
{
    public void Configure(EntityTypeBuilder<ActionItem> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).IsRequired().HasMaxLength(300);
        builder.Property(x => x.Description).HasMaxLength(1000);
        builder.HasOne<GovernanceMeeting>()
            .WithMany()
            .HasForeignKey(x => x.GovernanceMeetingId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(x => new { x.OrganizationId, x.GovernanceMeetingId });
    }
}
