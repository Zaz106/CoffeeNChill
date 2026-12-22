using System.Net.Http.Headers;
using CoffeeNChill.Gateway.Configuration;
using CoffeeNChill.Gateway.Interfaces;
using CoffeeNChill.Gateway.Models;
using CoffeeNChill.Gateway.Services.Auth;
using CoffeeNChill.Gateway.Tests.Fakes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using MsOptions = Microsoft.Extensions.Options.Options;

namespace CoffeeNChill.Gateway.Tests;

/// <summary>Boots the real gateway in memory with fake storage and a fake Functions host.</summary>
public sealed class GatewayFactory : WebApplicationFactory<Program>
{
    public const string SigningKey = "integration-test-signing-key-0123456789-abcdefghij";

    public InMemoryUserRepository Users { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = SigningKey,
            ["Jwt:Issuer"] = "CoffeeNChill.Gateway",
            ["Jwt:Audience"] = "CoffeeNChill.Clients",
            ["Jwt:ExpiryMinutes"] = "60",
            ["SeedAdmin:Email"] = "",
            ["SeedAdmin:Password"] = ""
        }));

        builder.ConfigureServices(services =>
        {
            Replace<IUserRepository>(services, Users);
            Replace<IFunctionsClient>(services, new FakeFunctionsClient());

            var seeder = services.Where(d => d.ImplementationType == typeof(AdminSeeder)).ToList();
            foreach (var descriptor in seeder) services.Remove(descriptor);
        });
    }

    /// <summary>Creates a signed token for a user with the given role, as the real login would.</summary>
    public string TokenFor(string role, string email = "tester@coffeenchill.ac.za")
    {
        var jwt = new JwtOptions
        {
            Issuer = "CoffeeNChill.Gateway",
            Audience = "CoffeeNChill.Clients",
            ExpiryMinutes = 60,
            Key = SigningKey
        };
        var user = new UserEntity { PartitionKey = role, RowKey = email, FullName = "Test User", PasswordHash = "x" };
        return new JwtTokenService(MsOptions.Create(jwt)).Create(user).AccessToken;
    }

    public HttpClient ClientFor(string? role)
    {
        var client = CreateClient();
        if (role is not null)
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", TokenFor(role));
        return client;
    }

    private static void Replace<T>(IServiceCollection services, T instance) where T : class
    {
        foreach (var descriptor in services.Where(d => d.ServiceType == typeof(T)).ToList())
            services.Remove(descriptor);
        services.AddSingleton(instance);
    }
}
