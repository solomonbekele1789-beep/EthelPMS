using System.Diagnostics;
using Microsoft.AspNetCore.Http;
using NGO.PMS.SharedKernel.Domain;

namespace NGO.PMS.Monitoring.API.Middleware;

public sealed class MonitoringEnrichmentMiddleware
{
    private readonly RequestDelegate _next;

    public MonitoringEnrichmentMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, ICurrentUserService currentUser)
    {
        try
        {
            if (currentUser.IsAuthenticated)
            {
                var tenantId = currentUser.OrganizationId.ToString();
                Activity.Current?.SetBaggage("tenant.id", tenantId);
                Activity.Current?.SetTag("tenant.id", tenantId);
            }
        }
        catch
        {
            // Never block requests due to monitoring
        }

        await _next(context);
    }
}
