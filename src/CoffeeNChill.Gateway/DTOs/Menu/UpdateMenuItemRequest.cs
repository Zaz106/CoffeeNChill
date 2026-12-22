using System.ComponentModel.DataAnnotations;

namespace CoffeeNChill.Gateway.DTOs.Menu;

/// <summary>Request body for updating an existing menu item (category and SKU come from the route).</summary>
public class UpdateMenuItemRequest
{
    /// <summary>Display name.</summary>
    /// <example>Double Espresso</example>
    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Short menu description.</summary>
    /// <example>Two shots, extra strong.</example>
    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    /// <summary>Price in rand.</summary>
    /// <example>32.00</example>
    [Range(0, 10000)]
    public double Price { get; set; }

    /// <summary>Whether the item can currently be ordered.</summary>
    /// <example>true</example>
    public bool IsAvailable { get; set; }
}
