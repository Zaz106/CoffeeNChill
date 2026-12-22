using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace CoffeeNChill.Gateway.Swagger;

/// <summary>
/// Adds the Bearer security requirement (the padlock) and 401/403 responses only to
/// operations that actually require authorization.
/// </summary>
public sealed class AuthorizeOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var metadata = context.ApiDescription.ActionDescriptor.EndpointMetadata;
        var authorize = metadata.OfType<IAuthorizeData>().ToList();
        var allowsAnonymous = metadata.OfType<IAllowAnonymous>().Any();

        if (authorize.Count == 0 || allowsAnonymous) return;

        operation.Security =
        [
            new OpenApiSecurityRequirement
            {
                [new OpenApiSecurityScheme
                {
                    Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                }] = []
            }
        ];

        operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Missing or invalid bearer token." });

        if (authorize.Any(a => !string.IsNullOrWhiteSpace(a.Roles)))
            operation.Responses.TryAdd("403", new OpenApiResponse { Description = "The caller's role is not allowed." });

        var roles = authorize.Select(a => a.Roles).Where(r => !string.IsNullOrWhiteSpace(r)).Distinct().ToList();
        if (roles.Count > 0)
            operation.Description = $"{operation.Description}{(string.IsNullOrEmpty(operation.Description) ? "" : "\n\n")}**Required role:** {string.Join(", ", roles)}".Trim();
    }
}
