using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NGO.PMS.Monitoring.Application.Services;
using NGO.PMS.Monitoring.Infrastructure.Channels;
using NGO.PMS.Monitoring.Infrastructure.HealthChecks;
using NGO.PMS.Monitoring.Infrastructure.OTel;
using NGO.PMS.Monitoring.Infrastructure.Persistence;
using NGO.PMS.Monitoring.Infrastructure.Services;
using OpenTelemetry.Trace;

namespace NGO.PMS.Monitoring.Infrastructure.Extensions;

public static class MonitoringInfrastructureExtensions
{
    public static IServiceCollection AddMonitoringModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? configuration.GetConnectionString("Default")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");

        services.AddDbContext<MonitoringDbContext>(options =>
            options
                .UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention());

        // Ingestion channel (singleton — shared across all requests)
        var channel = new EventIngestionChannel();
        services.AddSingleton<EventIngestionChannel>(channel);
        services.AddSingleton<IEventIngestionChannel>(channel);

        // Background service that drains the channel to DB
        services.AddHostedService<SystemEventIngestionService>();

        // Correlation services
        services.AddScoped<IActiveTenantCounter, ActiveTenantCounter>();
        services.AddScoped<IScopeClassifier, ScopeClassifier>();

        // Health aggregator
        services.AddScoped<ISystemHealthAggregator, SystemHealthAggregator>();
        services.AddScoped<IMonitoringRepository, MonitoringRepository>();
        services.AddScoped<ISuperAdminRecipientProvider, SuperAdminRecipientProvider>();

        // Health checks (extend existing registration)
        services.AddHealthChecks()
            .AddCheck<DiskSpaceHealthCheck>("disk_space", tags: ["infrastructure"])
            .AddCheck<MemoryHealthCheck>("memory", tags: ["infrastructure"]);

        return services;
    }

    public static TracerProviderBuilder AddMonitoringInstrumentation(
        this TracerProviderBuilder builder)
    {
        return builder.AddProcessor<MonitoringActivityProcessor>();
    }
}
