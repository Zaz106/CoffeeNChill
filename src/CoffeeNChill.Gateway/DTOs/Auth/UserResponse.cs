namespace CoffeeNChill.Gateway.DTOs.Auth;

/// <summary>A registered user. Never includes the password or its hash.</summary>
public class UserResponse
{
    /// <example>barista@coffeenchill.ac.za</example>
    public string Email { get; set; } = string.Empty;

    /// <example>Thandi Barista</example>
    public string FullName { get; set; } = string.Empty;

    /// <example>Staff</example>
    public string Role { get; set; } = string.Empty;

    /// <summary>When the account was created (UTC).</summary>
    public DateTime CreatedDate { get; set; }
}
