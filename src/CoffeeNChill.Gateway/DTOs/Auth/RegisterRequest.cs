using System.ComponentModel.DataAnnotations;

namespace CoffeeNChill.Gateway.DTOs.Auth;

/// <summary>Request body for creating an account.</summary>
public class RegisterRequest
{
    /// <summary>Email address, used as the login name.</summary>
    /// <example>barista@coffeenchill.ac.za</example>
    [Required, EmailAddress, StringLength(254)]
    public string Email { get; set; } = string.Empty;

    /// <summary>8 to 128 characters with at least one letter and one digit.</summary>
    /// <example>Barista#2026</example>
    [Required, StringLength(128, MinimumLength = 8)]
    [RegularExpression(@"^(?=.*[A-Za-z])(?=.*\d).+$", ErrorMessage = "Password must contain at least one letter and one digit.")]
    public string Password { get; set; } = string.Empty;

    /// <summary>Display name.</summary>
    /// <example>Thandi Barista</example>
    [Required, StringLength(100, MinimumLength = 2)]
    public string FullName { get; set; } = string.Empty;

    /// <summary>
    /// <c>Customer</c> (default), <c>Staff</c> or <c>Admin</c>. Only an Admin's token may
    /// create Staff or Admin accounts.
    /// </summary>
    /// <example>Customer</example>
    public string? Role { get; set; }
}
