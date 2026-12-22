namespace CoffeeNChill.Gateway.Constants;

/// <summary>The three roles a CoffeeNChill user can hold.</summary>
public static class AppRoles
{
    public const string Admin = "Admin";
    public const string Staff = "Staff";
    public const string Customer = "Customer";

    public static readonly IReadOnlyList<string> All = [Admin, Staff, Customer];

    /// <summary>Case-insensitive lookup returning the canonical role name.</summary>
    public static bool TryNormalize(string? value, out string role)
    {
        role = All.FirstOrDefault(r => string.Equals(r, value?.Trim(), StringComparison.OrdinalIgnoreCase)) ?? string.Empty;
        return role.Length > 0;
    }
}
