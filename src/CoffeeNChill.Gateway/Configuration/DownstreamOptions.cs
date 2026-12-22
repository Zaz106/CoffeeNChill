namespace CoffeeNChill.Gateway.Configuration;

/// <summary>Settings for the Azure Functions host the gateway forwards requests to.</summary>
public sealed class DownstreamOptions
{
    public const string SectionName = "Downstream";

    /// <summary>Base address of the Functions host, e.g. <c>http://functions:80/</c>.</summary>
    public string FunctionsBaseUrl { get; set; } = string.Empty;

    /// <summary>Per-request timeout in seconds.</summary>
    public int TimeoutSeconds { get; set; } = 30;
}
