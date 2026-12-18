using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NGO.PMS.FieldOps.Application.Contracts;
using NGO.PMS.FieldOps.Infrastructure.Persistence;
using NGO.PMS.SharedKernel.Outbox;
using NGO.PMS.SharedKernel.Persistence;

namespace NGO.PMS.FieldOps.API;

public static class FieldOpsModuleExtensions
{
    public static IServiceCollection AddFieldOpsModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection not configured.");

        services.AddDbContext<FieldOpsDbContext>((sp, options) =>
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

        services.AddScoped<IFieldOpsDbContext>(provider => provider.GetRequiredService<FieldOpsDbContext>());
        services.AddScoped<OutboxWriter<FieldOpsDbContext>>();

        services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(FieldOpsModuleExtensions).Assembly));

        return services;
    }

    public static IApplicationBuilder UseFieldOpsModule(this IApplicationBuilder app)
    {
        return app;
    }
}
