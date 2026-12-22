using System.ComponentModel.DataAnnotations;

namespace CoffeeNChill.Gateway.DTOs.Auth;

/// <summary>Request body for logging in.</summary>
public class LoginRequest
{
    /// <example>admin@coffeenchill.ac.za</example>
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = string.Empty;

    /// <example>Admin@12345</example>
    [Required, StringLength(128)]
    public string Password { get; set; } = string.Empty;
}
