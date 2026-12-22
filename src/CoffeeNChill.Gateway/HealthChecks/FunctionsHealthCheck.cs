using CoffeeNChill.Gateway.Interfaces;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace CoffeeNChill.Gateway.HealthChecks;

/// <summary>Healthy when the Azure Functions host answers HTTP requests.</summary>
public sealed class FunctionsHealthCheck(IFunctionsClient functions) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        await functions.IsReachableAsync(cancellationToken)
            ? HealthCheckResult.Healthy("Functions host is reachable.")
            : HealthCheckResult.Unhealthy("Functions host is unreachable.");
}
