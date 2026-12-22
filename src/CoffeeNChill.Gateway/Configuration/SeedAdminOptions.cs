namespace CoffeeNChill.Gateway.Configuration;

/// <summary>The first Admin account, created on start-up when configured (section <c>SeedAdmin</c>).</summary>
public sealed class SeedAdminOptions
{
    public const string SectionName = "SeedAdmin";

    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string FullName { get; set; } = "CoffeeNChill Manager";
}
