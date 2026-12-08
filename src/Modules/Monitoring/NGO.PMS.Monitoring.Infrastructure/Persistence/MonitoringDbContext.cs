using Microsoft.EntityFrameworkCore;
using NGO.PMS.Monitoring.Domain.Entities;

namespace NGO.PMS.Monitoring.Infrastructure.Persistence;

public class MonitoringDbContext : DbContext
{
    public MonitoringDbContext(DbContextOptions<MonitoringDbContext> options) : base(options) { }

    public DbSet<SystemEvent> SystemEvents => Set<SystemEvent>();
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<IncidentOccurrence> IncidentOccurrences => Set<IncidentOccurrence>();
    public DbSet<IncidentNote> IncidentNotes => Set<IncidentNote>();
    public DbSet<HealthCheckResult> HealthCheckResults => Set<HealthCheckResult>();
    public DbSet<AlertThreshold> AlertThresholds => Set<AlertThreshold>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("monitoring");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(MonitoringDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
