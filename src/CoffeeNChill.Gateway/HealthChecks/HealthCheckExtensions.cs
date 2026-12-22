using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CoffeeNChill.Gateway.HealthChecks;

public static class HealthCheckExtensions
{
    public static IServiceCollection AddCoffeeNChillHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddCheck<UsersTableHealthCheck>("users-table")
            .AddCheck<FunctionsHealthCheck>("functions");
        return services;
    }

    /// <summary>Maps anonymous <c>/health</c>: JSON per dependency, HTTP 503 when any is unhealthy.</summary>
    public static IEndpointRouteBuilder MapCoffeeNChillHealthChecks(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHealthChecks("/health", new HealthCheckOptions { ResponseWriter = WriteJsonAsync })
            .AllowAnonymous();
        return endpoints;
    }

    private static Task WriteJsonAsync(HttpContext context, HealthReport report)
    {
        var body = new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
                description = e.Value.Description
            })
        };
        context.Response.ContentType = "application/json";
        return context.Response.WriteAsync(JsonSerializer.Serialize(body, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
    }
}
