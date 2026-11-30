using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NGO.PMS.Notifications.Application.Abstractions;
using NGO.PMS.Notifications.Application.Services;
using NGO.PMS.Notifications.Infrastructure.Persistence;
using NGO.PMS.Notifications.Infrastructure.Services;
using NGO.PMS.SharedKernel.Outbox;

namespace NGO.PMS.Notifications.API;

public static class NotificationsModuleExtensions
{
    public static IServiceCollection AddNotificationsModule(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("DefaultConnection not configured.");

        services.AddDbContext<NotificationsDbContext>((sp, options) =>
        {
            options.UseNpgsql(connectionString, npgsql =>
                npgsql.MigrationsHistoryTable("__EFMigrationsHistory_Notifications", "collab"))
            .UseSnakeCaseNamingConvention();
            options.AddInterceptors(
                sp.GetRequiredService<NGO.PMS.SharedKernel.Persistence.AuditableEntityInterceptor>(),
                sp.GetRequiredService<NGO.PMS.SharedKernel.Persistence.SoftDeleteInterceptor>(),
                sp.GetRequiredService<NGO.PMS.SharedKernel.Persistence.TenantConnectionInterceptor>(),
                sp.GetRequiredService<NGO.PMS.SharedKernel.Persistence.DomainEventDispatchInterceptor>());
        });

        services.AddScoped<INotificationsDbContext>(sp => sp.GetRequiredService<NotificationsDbContext>());
        services.AddScoped<OutboxWriter<NotificationsDbContext>>();
        services.AddScoped<INotificationSender, LogNotificationSender>();

        // SMS Gateway: use HttpSmsSender when configured, NullSmsSender in Development
        var smsProvider = configuration["Sms:Provider"];
        var smsApiUrl = configuration[$"Sms:{smsProvider}:ApiUrl"];
        if (!string.IsNullOrEmpty(smsApiUrl))
        {
            services.AddHttpClient<ISmsSender, HttpSmsSender>();
        }
        else
        {
            services.AddScoped<ISmsSender, NullSmsSender>();
        }

        return services;
    }
}
