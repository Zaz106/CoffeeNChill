namespace CoffeeNChill.Gateway.Services.Downstream;

/// <summary>Raised when the Functions host answers with a non-success status code.</summary>
public sealed class DownstreamException(int statusCode, string detail) : Exception(detail)
{
    public int StatusCode { get; } = statusCode;

    public string Detail { get; } = detail;
}
