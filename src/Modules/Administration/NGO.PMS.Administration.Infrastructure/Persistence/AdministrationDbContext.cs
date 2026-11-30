using Microsoft.EntityFrameworkCore;
using NGO.PMS.Administration.Application.Abstractions;
using NGO.PMS.Administration.Domain.Entities;
using NGO.PMS.SharedKernel.Domain;
using NGO.PMS.SharedKernel.Outbox;
using NGO.PMS.SharedKernel.Persistence;

namespace NGO.PMS.Administration.Infrastructure.Persistence;

public class AdministrationDbContext : MultiTenantDbContext, IAdministrationDbContext
{
    public DbSet<OfficeFacility> OfficeFacilities => Set<OfficeFacility>();
    public DbSet<OfficeSupplyItem> OfficeSupplyItems => Set<OfficeSupplyItem>();
    public DbSet<AdminServiceRequest> AdminServiceRequests => Set<AdminServiceRequest>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    public AdministrationDbContext(DbContextOptions<AdministrationDbContext> options, ICurrentUserService currentUser)
        : base(options, currentUser) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("admin");
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AdministrationDbContext).Assembly);
        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
    }
}
