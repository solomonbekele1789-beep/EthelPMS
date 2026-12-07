using NGO.PMS.SharedKernel.Authorization;
using NGO.PMS.SharedKernel.MultiTenancy;

namespace NGO.PMS.API.Middleware;

/// <summary>
/// Checks whether the current tenant has access to the requested module.
/// Returns 403 MODULE_DISABLED if the module is not enabled for the tenant's subscription.
///
/// Resolution order:
///   1. [RequireModule("name")] attribute on the matched endpoint (explicit, authoritative)
///   2. RouteToModule path-prefix dictionary (legacy fallback for unannotated controllers)
/// </summary>
public sealed class ModuleAccessMiddleware(RequestDelegate next)
{
    // Legacy fallback: maps the 4th URL segment to a module name.
    // Prefer [RequireModule] on controllers instead of adding new entries here.
    internal static readonly Dictionary<string, string> RouteToModule = new(StringComparer.OrdinalIgnoreCase)
    {
        ["projects"] = "projects",
        ["results-framework"] = "results-framework",
        ["intervention-areas"] = "projects",
        ["planning"] = "planning",
        ["plans"] = "planning",
        ["activities"] = "planning",
        ["dip"] = "planning",
        ["reporting"] = "reporting",
        ["reports"] = "reporting",
        ["meal"] = "meal",
        ["meal-plans"] = "meal",
        ["indicators"] = "meal",
        ["evaluations"] = "meal",
        ["participants"] = "participants",
        ["graduation"] = "participants",
        ["graduation-criteria"] = "participants",
        ["procurement"] = "procurement",
        ["purchase-requests"] = "procurement",
        ["purchase-orders"] = "procurement",
        ["vendors"] = "procurement",
        ["fund-accounting"] = "fund-accounting",
        ["budgets"] = "fund-accounting",
        ["journal-entries"] = "fund-accounting",
        ["accounts"] = "fund-accounting",
        ["assets"] = "assets",
        ["training"] = "training",
        ["trainings"] = "training",
        ["tasks"] = "tasks",
        ["risks"] = "risk",
        ["donors"] = "donors",
        ["grants"] = "donors",
        ["chat"] = "chat",
        ["chat-rooms"] = "chat",
        ["notifications"] = "notifications",
        ["documents"] = "documents",
        ["feedback"] = "feedback",
        ["dashboards"] = "dashboards",
        ["settings"] = "settings",
        ["knowledge"] = "knowledge",
        ["partnerships"] = "partnerships",
        ["system-reports"] = "system-reports",
        ["import-export"] = "import-export",
    };

    internal static IReadOnlyCollection<string> AllModuleNames =>
        RouteToModule.Values.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

    public async Task InvokeAsync(HttpContext context)
    {
        var moduleName = ResolveModuleName(context);

        if (moduleName is not null)
        {
            var tenantAccessor = context.RequestServices.GetService<ITenantContextAccessor>();
            var tenant = tenantAccessor?.CurrentTenant;

            if (tenant is not null &&
                !tenant.EnabledModules.Contains(moduleName, StringComparer.OrdinalIgnoreCase))
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json";
                await context.Response.WriteAsJsonAsync(new
                {
                    success = false,
                    code = "MODULE_DISABLED",
                    message = $"Module '{moduleName}' is not enabled for this organization.",
                    errors = new[] { $"Module '{moduleName}' is not enabled for this organization." }
                });
                return;
            }
        }

        await next(context);
    }

    private static string? ResolveModuleName(HttpContext context)
    {
        // 1. Explicit attribute wins — no URL parsing needed
        var endpoint = context.GetEndpoint();
        var attribute = endpoint?.Metadata.GetMetadata<RequireModuleAttribute>();
        if (attribute is not null)
            return attribute.ModuleName;

        // 2. Legacy fallback: infer from URL segment
        var path = context.Request.Path.Value?.ToLowerInvariant() ?? string.Empty;
        if (!path.StartsWith("/api/v1/"))
            return null;

        var segment = path.Split('/').ElementAtOrDefault(3);
        return segment is not null && RouteToModule.TryGetValue(segment, out var name) ? name : null;
    }
}
