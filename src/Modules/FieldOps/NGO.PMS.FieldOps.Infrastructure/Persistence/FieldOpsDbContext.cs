using Microsoft.EntityFrameworkCore;
using NGO.PMS.FieldOps.Application.Contracts;
using NGO.PMS.FieldOps.Domain.Entities;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Outbox;
using NGO.PMS.SharedKernel.Persistence;

namespace NGO.PMS.FieldOps.Infrastructure.Persistence;

public class FieldOpsDbContext : MultiTenantDbContext, IFieldOpsDbContext
{
    public DbSet<FieldVisit> FieldVisits => Set<FieldVisit>();
    public DbSet<FieldVisitChecklistItem> FieldVisitChecklistItems => Set<FieldVisitChecklistItem>();
    public DbSet<FieldReport> FieldReports => Set<FieldReport>();
    public DbSet<OfflineSyncBatch> OfflineSyncBatches => Set<OfflineSyncBatch>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public FieldOpsDbContext(DbContextOptions<FieldOpsDbContext> options, ICurrentUserService currentUser)
        : base(options, currentUser)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("fieldops");
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FieldOpsDbContext).Assembly);
        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
    }
}
