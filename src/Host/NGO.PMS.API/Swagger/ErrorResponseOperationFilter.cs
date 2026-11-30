using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi;
using System.Text.Json.Nodes;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace NGO.PMS.API.Swagger;

/// <summary>
/// Automatically adds standard error response documentation to all API operations.
/// Avoids having to annotate every controller action with [ProducesResponseType].
/// </summary>
public class ErrorResponseOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        // ── Shared error schema ───────────────────────────────────────────────
        var errorSchema = new OpenApiSchema
        {
            Type = JsonSchemaType.Object,
            Properties = new Dictionary<string, IOpenApiSchema>
            {
                ["success"] = new OpenApiSchema { Type = JsonSchemaType.Boolean },
                ["code"]    = new OpenApiSchema { Type = JsonSchemaType.String },
                ["message"] = new OpenApiSchema { Type = JsonSchemaType.String },
                ["detail"]  = new OpenApiSchema { Type = JsonSchemaType.String },
                ["errorDetails"] = new OpenApiSchema
                {
                    Type  = JsonSchemaType.Array,
                    Items = new OpenApiSchema
                    {
                        Type = JsonSchemaType.Object,
                        Properties = new Dictionary<string, IOpenApiSchema>
                        {
                            ["code"]    = new OpenApiSchema { Type = JsonSchemaType.String },
                            ["message"] = new OpenApiSchema { Type = JsonSchemaType.String },
                            ["field"]   = new OpenApiSchema { Type = JsonSchemaType.String | JsonSchemaType.Null }
                        }
                    }
                }
            }
        };

        var errorContent = new Dictionary<string, OpenApiMediaType>
        {
            ["application/json"] = new() { Schema = errorSchema }
        };

        operation.Responses ??= new OpenApiResponses();

        // 400 Bad Request — validation errors (FluentValidation pipeline)
        if (!operation.Responses.ContainsKey("400"))
        {
            operation.Responses["400"] = new OpenApiResponse
            {
                Description = "Validation error — one or more input fields are invalid.",
                Content = errorContent
            };
        }

        // 422 Unprocessable Entity — business rule violation
        if (!operation.Responses.ContainsKey("422"))
        {
            operation.Responses["422"] = new OpenApiResponse
            {
                Description = "Business rule violation — the request is structurally valid but violates domain rules.",
                Content = errorContent
            };
        }

        // Check for [Authorize] on the action or its declaring class
        var hasAuthorize =
            context.MethodInfo.GetCustomAttributes(true).OfType<IAuthorizeData>().Any()
            || (context.MethodInfo.DeclaringType?.GetCustomAttributes(true).OfType<IAuthorizeData>().Any() ?? false);

        var hasAllowAnonymous =
            context.MethodInfo.GetCustomAttributes(true).OfType<IAllowAnonymous>().Any();

        if (hasAuthorize && !hasAllowAnonymous)
        {
            // 401 Unauthorized — missing/expired JWT
            if (!operation.Responses.ContainsKey("401"))
            {
                operation.Responses["401"] = new OpenApiResponse
                {
                    Description = "Unauthorized — missing or expired access token.",
                    Content = errorContent
                };
            }

            // 403 Forbidden — authenticated but lacks required permission
            if (!operation.Responses.ContainsKey("403"))
            {
                operation.Responses["403"] = new OpenApiResponse
                {
                    Description = "Forbidden — you lack the required permission for this action.",
                    Content = errorContent
                };
            }
        }

        // 429 Too Many Requests — global rate limiter
        if (!operation.Responses.ContainsKey("429"))
        {
            operation.Responses["429"] = new OpenApiResponse
            {
                Description = "Too many requests — rate limit exceeded. See Retry-After header.",
                Content = errorContent,
                Headers = new Dictionary<string, IOpenApiHeader>
                {
                    ["Retry-After"] = new OpenApiHeader
                    {
                        Schema      = new OpenApiSchema { Type = JsonSchemaType.Integer },
                        Description = "Number of seconds to wait before retrying."
                    }
                }
            };
        }

        // 500 Internal Server Error — unhandled exception
        if (!operation.Responses.ContainsKey("500"))
        {
            operation.Responses["500"] = new OpenApiResponse
            {
                Description = "Internal server error — an unexpected error occurred.",
                Content = errorContent
            };
        }
    }
}
