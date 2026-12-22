namespace CoffeeNChill.Gateway.DTOs.Auth;

/// <summary>Successful login: the bearer token to send as <c>Authorization: Bearer {accessToken}</c>.</summary>
public class AuthResponse
{
    /// <summary>Signed JWT.</summary>
    public string AccessToken { get; set; } = string.Empty;

    /// <example>Bearer</example>
    public string TokenType { get; set; } = "Bearer";

    /// <summary>UTC time the token expires.</summary>
    public DateTimeOffset ExpiresAtUtc { get; set; }

    /// <example>barista@coffeenchill.ac.za</example>
    public string Email { get; set; } = string.Empty;

    /// <example>Thandi Barista</example>
    public string FullName { get; set; } = string.Empty;

    /// <example>Staff</example>
    public string Role { get; set; } = string.Empty;
}
