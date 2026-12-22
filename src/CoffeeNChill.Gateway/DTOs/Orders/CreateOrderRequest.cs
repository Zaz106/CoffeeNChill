using System.ComponentModel.DataAnnotations;

namespace CoffeeNChill.Gateway.DTOs.Orders;

/// <summary>Request body for placing an order.</summary>
public class CreateOrderRequest
{
    /// <summary>Name of the customer collecting the order.</summary>
    /// <example>Jane Smith</example>
    [Required, StringLength(100)]
    public string CustomerName { get; set; } = string.Empty;

    /// <summary>SKUs of the menu items ordered (each SKU once, 1 to 50 items).</summary>
    /// <example>["COF-001", "PAS-104"]</example>
    [Required, MinLength(1), MaxLength(50)]
    public string[] SelectedItemSKUs { get; set; } = [];

    /// <summary>Order total in rand (as declared by the client).</summary>
    /// <example>65.00</example>
    [Required, Range(0, 100000)]
    public double? TotalPrice { get; set; }
}
