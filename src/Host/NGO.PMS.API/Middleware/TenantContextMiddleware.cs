using NGO.PMS.PlatformAdmin.Application.Abstractions;
using NGO.PMS.SharedKernel.MultiTenancy;

namespace NGO.PMS.API.Middleware;

/// <summary>
/// Validates platform maintenance mode and tenant operational state
/// (Active, Trial, ReadOnly TrialExpired, ReadOnly Paused, Suspended/Decommissioned).
/// </summary>
public sealed class TenantContextMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value?.ToLowerInvariant() ?? string.Empty;

        // Always allow health, auth, public onboarding, and platform-admin endpoints
        if (!path.StartsWith("/api/v1/auth") &&
            !path.StartsWith("/api/v1/onboarding") &&
            !path.StartsWith("/api/v1/platform") &&
            !path.StartsWith("/health"))
        {
            var isSuperAdmin = context.User.Claims.Any(c =>
                c.Type == "roles" && string.Equals(c.Value, "SuperAdmin", StringComparison.OrdinalIgnoreCase));

            if (!isSuperAdmin)
            {
                var maintenanceState = context.RequestServices.GetService<IPlatformMaintenanceState>();
                if (maintenanceState is not null && await maintenanceState.IsMaintenanceModeEnabledAsync(context.RequestAborted))
                {
                    context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                    context.Response.ContentType = "application/json";
                    await context.Response.WriteAsJsonAsync(new
                    {
                        success = false,
                        code = "PLATFORM_MAINTENANCE",
                        message = "EthelPMS is currently undergoing scheduled maintenance. Please try again shortly."
                    });
                    return;
                }
            }

            var tenantAccessor = context.RequestServices.GetService<ITenantContextAccessor>();
            var tenant = tenantAccessor?.CurrentTenant;

            if (tenant is not null)
            {
                var isSafeMethod = HttpMethods.IsGet(context.Request.Method)
                    || HttpMethods.IsHead(context.Request.Method)
                    || HttpMethods.IsOptions(context.Request.Method);

                if (string.Equals(tenant.Status, "Paused", StringComparison.OrdinalIgnoreCase))
                {
                    if (!isSafeMethod)
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        context.Response.ContentType = "application/json";
                        await context.Response.WriteAsJsonAsync(new
                        {
                            success = false,
                            code = "TENANT_PAUSED",
                            message = "This organization workspace is currently paused in read-only mode by platform administration."
                        });
                        return;
                    }
                }
                else if (string.Equals(tenant.Status, "TrialExpired", StringComparison.OrdinalIgnoreCase))
                {
                    var isReadOnly = string.Equals(tenant.TrialLockMode, "ReadOnly", StringComparison.OrdinalIgnoreCase);
                    if (!isReadOnly || !isSafeMethod)
                    {
                        context.Response.StatusCode = StatusCodes.Status403Forbidden;
                        context.Response.ContentType = "application/json";
                        await context.Response.WriteAsJsonAsync(new
                        {
                            success = false,
                            code = isReadOnly ? "TRIAL_EXPIRED_READONLY" : "TRIAL_EXPIRED",
                            message = isReadOnly
                                ? "Your 30-day free trial has ended. Workspace is currently in read-only mode."
                                : "Your 30-day free trial has expired. Please contact support to activate your subscription."
                        });
                        return;
                    }
                }
                else if (!tenant.IsActive)
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    context.Response.ContentType = "application/json";
                    await context.Response.WriteAsJsonAsync(new
                    {
                        success = false,
                        code = "TENANT_SUSPENDED",
                        message = "This organization account is currently suspended or inactive."
                    });
                    return;
                }
            }
        }

        await next(context);
    }
}
