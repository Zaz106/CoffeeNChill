using System.Reflection;
using CoffeeNChill.Gateway.Swagger;
using Microsoft.OpenApi.Models;

namespace CoffeeNChill.Gateway.Extensions;

public static class SwaggerServiceExtensions
{
    private const string Description = """
        Secure unified gateway for the CoffeeNChill canteen system.

        **Public (no login):** view the menu, place an order, track an order, register a Customer account, log in.

        **Staff only (Admin or Staff token):** change the menu, manage staff documents, update order status.

        1. Call `POST /api/auth/login` and find `"accessToken"` in the response body.
        2. Copy **only the token text between the quotes** (it starts with `eyJ`). Do not copy the quotes, the word `Bearer` or the rest of the JSON.
        3. Click **Authorize** (top right), paste the token into the Value box, click **Authorize**, then **Close**.
        4. Check it with `GET /api/auth/me`. A 401 means the token was copied wrongly or has expired (tokens last 60 minutes).
        5. Padlock icons mark the protected endpoints.
        """;

    public static IServiceCollection AddCoffeeNChillSwagger(this IServiceCollection services)
    {
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "CoffeeNChill API Gateway",
                Version = "v3.0",
                Description = Description
            });

            var xml = Path.Combine(AppContext.BaseDirectory, $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
            if (File.Exists(xml)) options.IncludeXmlComments(xml, includeControllerXmlComments: true);

            options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Type = SecuritySchemeType.Http,
                Scheme = "bearer",
                BearerFormat = "JWT",
                In = ParameterLocation.Header,
                Description = "Paste only the accessToken text returned by POST /api/auth/login: no quotes, no spaces and without the word Bearer."
            });
            options.OperationFilter<AuthorizeOperationFilter>();
        });
        return services;
    }

    /// <summary>Swagger stays enabled in every environment: the live VPS URL is the Swagger UI.</summary>
    public static WebApplication UseCoffeeNChillSwagger(this WebApplication app)
    {
        app.UseSwagger();
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/swagger/v1/swagger.json", "CoffeeNChill API v3.0");
            options.DocumentTitle = "CoffeeNChill API Gateway";
            options.EnablePersistAuthorization();
            options.DisplayRequestDuration();
        });
        return app;
    }
}
