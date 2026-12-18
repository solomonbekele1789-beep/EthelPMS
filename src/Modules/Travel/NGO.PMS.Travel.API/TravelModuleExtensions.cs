using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NGO.PMS.SharedKernel.Outbox;
using NGO.PMS.SharedKernel.Persistence;
using NGO.PMS.Travel.Application.Contracts;
using NGO.PMS.Travel.Application.Mappings;
using NGO.PMS.Travel.Infrastructure.Persistence;

namespace NGO.PMS.Travel.API;

public static class TravelModuleExtensions
{
    public static IServiceCollection AddTravelModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection string is missing.");

        services.AddDbContext<TravelDbContext>((sp, options) =>
        {
            options.UseNpgsql(connectionString)
                .UseSnakeCaseNamingConvention();
            options.AddInterceptors(
                sp.GetRequiredService<AuditableEntityInterceptor>(),
                sp.GetRequiredService<SoftDeleteInterceptor>(),
                sp.GetRequiredService<TenantConnectionInterceptor>(),
                sp.GetRequiredService<DomainEventDispatchInterceptor>()
            );
        });

        services.AddScoped<ITravelDbContext>(provider => provider.GetRequiredService<TravelDbContext>());
        services.AddScoped<OutboxWriter<TravelDbContext>>();

        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(TravelMappingProfile).Assembly));
        services.AddAutoMapper(cfg => cfg.AddProfile<TravelMappingProfile>());

        return services;
    }

    public static IApplicationBuilder UseTravelModule(this IApplicationBuilder app)
    {
        return app;
    }
}
