using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NGO.PMS.Contracts.Services;
using NGO.PMS.SharedKernel.Outbox;
using NGO.PMS.FundAccounting.Application.Abstractions;
using NGO.PMS.FundAccounting.Infrastructure.Persistence;
using NGO.PMS.FundAccounting.Infrastructure.Services;

namespace NGO.PMS.FundAccounting.API;

public static class FundAccountingModuleExtensions
{
    public static IServiceCollection AddFundAccountingModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection not configured.");

        services.AddDbContext<FundAccountingDbContext>((sp, options) =>
        {
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory_FundAccounting", "fundacct"))
            .UseSnakeCaseNamingConvention();
            options.AddInterceptors(
                sp.GetRequiredService<NGO.PMS.SharedKernel.Persistence.AuditableEntityInterceptor>(),
                sp.GetRequiredService<NGO.PMS.SharedKernel.Persistence.SoftDeleteInterceptor>(),
                sp.GetRequiredService<NGO.PMS.SharedKernel.Persistence.TenantConnectionInterceptor>(),
                sp.GetRequiredService<NGO.PMS.SharedKernel.Persistence.DomainEventDispatchInterceptor>());
        });

        services.AddScoped<IFundAccountingDbContext>(sp => sp.GetRequiredService<FundAccountingDbContext>());
        services.AddScoped<OutboxWriter<FundAccountingDbContext>>();
        services.AddScoped<IFundAccountingReadService, FundAccountingReadService>();

        return services;
    }
}
