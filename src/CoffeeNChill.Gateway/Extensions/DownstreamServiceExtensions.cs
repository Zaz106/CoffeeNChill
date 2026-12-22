using CoffeeNChill.Gateway.Configuration;
using CoffeeNChill.Gateway.Interfaces;
using CoffeeNChill.Gateway.Services.Downstream;
using Microsoft.Extensions.Options;

namespace CoffeeNChill.Gateway.Extensions;

public static class DownstreamServiceExtensions
{
    /// <summary>Registers the typed HttpClient used to reach the Azure Functions host.</summary>
    public static IServiceCollection AddFunctionsGateway(this IServiceCollection services, IConfiguration config)
    {
        services.AddOptions<DownstreamOptions>()
            .Bind(config.GetSection(DownstreamOptions.SectionName))
            .Validate(o => Uri.TryCreate(o.FunctionsBaseUrl, UriKind.Absolute, out _),
                "Downstream:FunctionsBaseUrl must be an absolute URL.")
            .Validate(o => o.TimeoutSeconds is > 0 and <= 300,
                "Downstream:TimeoutSeconds must be between 1 and 300.")
            .ValidateOnStart();

        services.AddHttpClient<IFunctionsClient, FunctionsClient>((sp, client) =>
        {
            var options = sp.GetRequiredService<IOptions<DownstreamOptions>>().Value;
            var baseUrl = options.FunctionsBaseUrl.EndsWith('/') ? options.FunctionsBaseUrl : options.FunctionsBaseUrl + "/";
            client.BaseAddress = new Uri(baseUrl);
            client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
        });

        return services;
    }
}
