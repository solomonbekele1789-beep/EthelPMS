using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NGO.PMS.Contracts.Services;
using NGO.PMS.Feedback.Application.Abstractions;
using NGO.PMS.Feedback.Infrastructure.Persistence;
using NGO.PMS.Feedback.Infrastructure.Services;
using NGO.PMS.SharedKernel.Outbox;

namespace NGO.PMS.Feedback.API;

public static class FeedbackModuleExtensions
{
    public static IServiceCollection AddFeedbackModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection not configured.");

        services.AddDbContext<FeedbackDbContext>((sp, options) =>
        {
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory_Feedback", "content"))
            .UseSnakeCaseNamingConvention();
            options.AddInterceptors(
                sp.GetRequiredService<NGO.PMS.SharedKernel.Persistence.AuditableEntityInterceptor>(),
                sp.GetRequiredService<NGO.PMS.SharedKernel.Persistence.SoftDeleteInterceptor>(),
                sp.GetRequiredService<NGO.PMS.SharedKernel.Persistence.TenantConnectionInterceptor>(),
                sp.GetRequiredService<NGO.PMS.SharedKernel.Persistence.DomainEventDispatchInterceptor>());
        });

        services.AddScoped<IFeedbackDbContext>(sp => sp.GetRequiredService<FeedbackDbContext>());
        services.AddScoped<OutboxWriter<FeedbackDbContext>>();
        services.AddScoped<IKoboRecordIngestor, KoboFeedbackIngestor>();

        return services;
    }
}
