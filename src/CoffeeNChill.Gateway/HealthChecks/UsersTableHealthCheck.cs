using CoffeeNChill.Gateway.Interfaces;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CoffeeNChill.Gateway.HealthChecks;

/// <summary>Healthy when the Users table can be reached (and is created if missing).</summary>
public sealed class UsersTableHealthCheck(IUserRepository users) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await users.EnsureReadyAsync(cancellationToken);
            return HealthCheckResult.Healthy("Users table is reachable.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Users table is unreachable.", ex);
        }
    }
}
