namespace CoffeeNChill.Gateway.DTOs.Menu;

/// <summary>A menu item as exposed by the gateway (storage keys are hidden from clients).</summary>
public class MenuItemResponse
{
    /// <summary>Menu category.</summary>
    /// <example>Hot Drinks</example>
    public string Category { get; set; } = string.Empty;

    /// <summary>Unique item SKU.</summary>
    /// <example>COF-001</example>
    public string Sku { get; set; } = string.Empty;

    /// <summary>Display name.</summary>
    /// <example>Espresso</example>
    public string Name { get; set; } = string.Empty;

    /// <summary>Short menu description.</summary>
    /// <example>Double shot of freshly ground espresso.</example>
    public string Description { get; set; } = string.Empty;

    /// <summary>Price in rand.</summary>
    /// <example>28.50</example>
    public double Price { get; set; }

    /// <summary>Whether the item can currently be ordered.</summary>
    /// <example>true</example>
    public bool IsAvailable { get; set; }
}
