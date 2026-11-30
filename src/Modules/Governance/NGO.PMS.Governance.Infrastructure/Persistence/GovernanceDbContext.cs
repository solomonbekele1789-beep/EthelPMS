using Microsoft.EntityFrameworkCore;
using NGO.PMS.Governance.Application.Abstractions;
using NGO.PMS.Governance.Domain.Entities;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Outbox;
using NGO.PMS.SharedKernel.Persistence;

namespace NGO.PMS.Governance.Infrastructure.Persistence;

public class GovernanceDbContext : MultiTenantDbContext, IGovernanceDbContext
{
    public DbSet<BoardMember> BoardMembers => Set<BoardMember>();
    public DbSet<GovernanceMeeting> GovernanceMeetings => Set<GovernanceMeeting>();
    public DbSet<BoardResolution> BoardResolutions => Set<BoardResolution>();
    public DbSet<ActionItem> ActionItems => Set<ActionItem>();
    public DbSet<OrganizationalPolicy> OrganizationalPolicies => Set<OrganizationalPolicy>();
    public DbSet<ComplianceFiling> ComplianceFilings => Set<ComplianceFiling>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public GovernanceDbContext(DbContextOptions<GovernanceDbContext> options, ICurrentUserService currentUser)
        : base(options, currentUser) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("governance");
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GovernanceDbContext).Assembly);
        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
    }
}
