using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NGO.PMS.Notifications.Application.Abstractions;
using NGO.PMS.Notifications.Application.Services;
using NGO.PMS.Notifications.Infrastructure.Persistence;
using NGO.PMS.Notifications.Infrastructure.Providers;
using NGO.PMS.Notifications.Infrastructure.Security;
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

        // AES-256-GCM Secret Vault & Typed HttpClient for multi-provider Email/SMS adapters
        services.AddSingleton<ISecretProtector, AesGcmSecretProtector>();
        services.AddHttpClient("NotificationProviders", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(15);
        });

        // Email Provider Adapters (Brevo, Resend, SendGrid, SMTP)
        services.AddScoped<IEmailProviderAdapter, BrevoEmailAdapter>();
        services.AddScoped<IEmailProviderAdapter, ResendEmailAdapter>();
        services.AddScoped<IEmailProviderAdapter, SendGridEmailAdapter>();
        services.AddScoped<IEmailProviderAdapter, SmtpEmailAdapter>();

        // SMS Provider Adapters (AfroMessage, GeezSMS, Ethio Telecom, Africa's Talking, Twilio)
        services.AddScoped<ISmsProviderAdapter, AfroMessageSmsAdapter>();
        services.AddScoped<ISmsProviderAdapter, GeezSmsAdapter>();
        services.AddScoped<ISmsProviderAdapter, EthioTelecomSmsAdapter>();
        services.AddScoped<ISmsProviderAdapter, AfricasTalkingSmsAdapter>();
        services.AddScoped<ISmsProviderAdapter, TwilioSmsAdapter>();

        // Routing Engine & Production Multi-Channel Sender
        services.AddScoped<INotificationDeliveryDispatcher, NotificationRoutingEngine>();
        services.AddScoped<INotificationSender, MultiChannelNotificationSender>();

        // Legacy ISmsSender fallback compatibility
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
