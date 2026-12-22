using CoffeeNChill.Gateway.Services.Downstream;

namespace CoffeeNChill.Gateway.DTOs.Orders;

/// <summary>Acknowledgement that an order was placed on the processing queue.</summary>
public class QueuedOrderResponse
{
    /// <summary>Generated order identifier. Use it to track the order.</summary>
    /// <example>ORD-20261102-3f2a9c1e4b7d4c6e8a1b2c3d4e5f6a7b</example>
    public string OrderId { get; set; } = string.Empty;

    /// <summary>UTC time the order was accepted.</summary>
    /// <example>2026-11-02T10:15:00Z</example>
    public DateTimeOffset OrderTimestamp { get; set; }

    /// <summary>Always <c>Queued</c>: processing happens asynchronously.</summary>
    /// <example>Queued</example>
    public string Status { get; set; } = "Queued";

    /// <summary>Relative URL to poll for the order's status.</summary>
    /// <example>/api/orders/status/ORD-20261102-3f2a9c1e4b7d4c6e8a1b2c3d4e5f6a7b</example>
    public string StatusUrl { get; set; } = string.Empty;

    public static QueuedOrderResponse From(FunctionsQueuedOrder order) => new()
    {
        OrderId = order.OrderId,
        OrderTimestamp = order.OrderTimestamp,
        Status = order.Status,
        StatusUrl = order.StatusUrl
    };
}
