using CoffeeNChill.Gateway.Services.Downstream;

namespace CoffeeNChill.Gateway.DTOs.Orders;

/// <summary>Current state of an order and the time it entered each stage.</summary>
public class OrderStatusResponse
{
    /// <example>ORD-20261102-3f2a9c1e4b7d4c6e8a1b2c3d4e5f6a7b</example>
    public string OrderId { get; set; } = string.Empty;

    /// <example>Jane Smith</example>
    public string CustomerName { get; set; } = string.Empty;

    /// <summary>Received, Preparing, Ready or Collected.</summary>
    /// <example>Preparing</example>
    public string Status { get; set; } = string.Empty;

    /// <example>65.00</example>
    public double TotalPrice { get; set; }

    /// <example>["COF-001", "PAS-104"]</example>
    public string[] SelectedItemSKUs { get; set; } = [];

    public DateTimeOffset OrderTimestamp { get; set; }

    public DateTimeOffset LastStatusChange { get; set; }

    public DateTimeOffset? ReceivedAt { get; set; }

    public DateTimeOffset? PreparingAt { get; set; }

    public DateTimeOffset? ReadyAt { get; set; }

    public DateTimeOffset? CollectedAt { get; set; }

    public static OrderStatusResponse From(FunctionsOrderStatus order) => new()
    {
        OrderId = order.OrderId,
        CustomerName = order.CustomerName,
        Status = order.Status,
        TotalPrice = order.TotalPrice,
        SelectedItemSKUs = order.SelectedItemSKUs,
        OrderTimestamp = order.OrderTimestamp,
        LastStatusChange = order.LastStatusChange,
        ReceivedAt = order.ReceivedAt,
        PreparingAt = order.PreparingAt,
        ReadyAt = order.ReadyAt,
        CollectedAt = order.CollectedAt
    };
}
