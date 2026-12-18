using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NGO.PMS.Contracts.Services;
using NGO.PMS.MEAL.Application.Abstractions;
using NGO.PMS.MEAL.Infrastructure.Persistence;
using NGO.PMS.MEAL.Infrastructure.Services;
using NGO.PMS.SharedKernel.Outbox;
using NGO.PMS.SharedKernel.Persistence;

namespace NGO.PMS.MEAL.API;

public static class MealModuleExtensions
{
    public static IServiceCollection AddMealModule(
        this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection not configured.");

        services.AddDbContext<MealDbContext>((sp, options) =>
        {
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory", "meal"))
            .UseSnakeCaseNamingConvention();
            options.AddInterceptors(
                sp.GetRequiredService<AuditableEntityInterceptor>(),
                sp.GetRequiredService<SoftDeleteInterceptor>(),
                sp.GetRequiredService<TenantConnectionInterceptor>(),
                sp.GetRequiredService<DomainEventDispatchInterceptor>());
        });

        services.AddScoped<IMealDbContext>(sp => sp.GetRequiredService<MealDbContext>());
        services.AddScoped<OutboxWriter<MealDbContext>>();
        services.AddScoped<IKoboRecordIngestor, KoboMealMeasurementIngestor>();

        return services;
    }
}
