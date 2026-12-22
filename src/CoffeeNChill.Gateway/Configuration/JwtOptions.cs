using System.Text;

namespace CoffeeNChill.Gateway.Configuration;

/// <summary>JWT signing and validation settings (section <c>Jwt</c>).</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    public int ExpiryMinutes { get; set; } = 60;

    /// <summary>HMAC signing secret. Must be at least 32 bytes; supplied through the environment, never committed.</summary>
    public string Key { get; set; } = string.Empty;

    public bool IsValid(out string error)
    {
        error = string.Empty;
        if (Encoding.UTF8.GetByteCount(Key ?? string.Empty) < 32)
            error = "Jwt:Key must be at least 32 bytes. Set JWT_KEY in the .env file.";
        else if (string.IsNullOrWhiteSpace(Issuer) || string.IsNullOrWhiteSpace(Audience))
            error = "Jwt:Issuer and Jwt:Audience are required.";
        else if (ExpiryMinutes is < 1 or > 1440)
            error = "Jwt:ExpiryMinutes must be between 1 and 1440.";
        return error.Length == 0;
    }
}
