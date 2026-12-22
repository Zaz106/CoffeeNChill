using System.ComponentModel.DataAnnotations;

namespace CoffeeNChill.Gateway.DTOs.Orders;

/// <summary>Request body for advancing an order to its next stage.</summary>
public class UpdateOrderStatusRequest
{
    /// <summary>Target stage. Only the next stage is accepted: Received → Preparing → Ready → Collected.</summary>
    /// <example>Preparing</example>
    [Required]
    [AllowedValues("Received", "Preparing", "Ready", "Collected")]
    public string Status { get; set; } = string.Empty;
}
