using System.ComponentModel.DataAnnotations;

namespace CoffeeNChill.Gateway.DTOs.Menu;

/// <summary>Request body for adding an item to the menu.</summary>
public class CreateMenuItemRequest
{
    /// <summary>Menu category (stored as the table PartitionKey).</summary>
    /// <example>Hot Drinks</example>
    [Required, StringLength(50, MinimumLength = 2)]
    [RegularExpression(@"^[^/\\#?]+$", ErrorMessage = "Category must not contain / \\ # or ?.")]
    public string Category { get; set; } = string.Empty;

    /// <summary>Unique item SKU (stored as the table RowKey). Letters, digits and hyphens only.</summary>
    /// <example>COF-001</example>
    [Required, StringLength(64)]
    [RegularExpression(@"^[A-Za-z0-9-]+$", ErrorMessage = "SKU may only contain letters, digits and hyphens.")]
    public string Sku { get; set; } = string.Empty;

    /// <summary>Display name.</summary>
    /// <example>Espresso</example>
    [Required, StringLength(100)]
    public string Name { get; set; } = string.Empty;

    /// <summary>Short menu description.</summary>
    /// <example>Double shot of freshly ground espresso.</example>
    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    /// <summary>Price in rand.</summary>
    /// <example>28.50</example>
    [Range(0, 10000)]
    public double Price { get; set; }

    /// <summary>Whether the item can currently be ordered.</summary>
    /// <example>true</example>
    public bool IsAvailable { get; set; } = true;
}
