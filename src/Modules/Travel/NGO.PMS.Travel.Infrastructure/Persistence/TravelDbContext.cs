using Microsoft.EntityFrameworkCore;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Outbox;
using NGO.PMS.SharedKernel.Persistence;
using NGO.PMS.Travel.Application.Contracts;
using NGO.PMS.Travel.Domain.Entities;
using NGO.PMS.Travel.Infrastructure.Persistence.Configurations;

namespace NGO.PMS.Travel.Infrastructure.Persistence;

public class TravelDbContext : MultiTenantDbContext, ITravelDbContext
{
    public DbSet<PerDiemRate> PerDiemRates => Set<PerDiemRate>();
    public DbSet<TravelRequest> TravelRequests => Set<TravelRequest>();
    public DbSet<TravelAdvance> TravelAdvances => Set<TravelAdvance>();
    public DbSet<ExpenseSettlement> ExpenseSettlements => Set<ExpenseSettlement>();
    public DbSet<SettlementLineItem> SettlementLineItems => Set<SettlementLineItem>();
    public DbSet<MissionReport> MissionReports => Set<MissionReport>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public TravelDbContext(DbContextOptions<TravelDbContext> options, ICurrentUserService currentUser)
        : base(options, currentUser)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("travel");
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TravelDbContext).Assembly);
        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
    }
}
