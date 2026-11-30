using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace NGO.PMS.API.Swagger;

/// <summary>
/// Adds the JWT Bearer security requirement to all Swagger operations that carry [Authorize].
/// Prevents the need to manually annotate each action with a security requirement.
/// </summary>
public class SecurityRequirementOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var hasAuthorize =
            context.MethodInfo.GetCustomAttributes(true).OfType<IAuthorizeData>().Any()
            || (context.MethodInfo.DeclaringType?.GetCustomAttributes(true).OfType<IAuthorizeData>().Any() ?? false);

        var hasAllowAnonymous =
            context.MethodInfo.GetCustomAttributes(true).OfType<IAllowAnonymous>().Any();

        if (!hasAuthorize || hasAllowAnonymous) return;

        operation.Security ??= [];
        operation.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer")] = new List<string>()
        });
    }
}
