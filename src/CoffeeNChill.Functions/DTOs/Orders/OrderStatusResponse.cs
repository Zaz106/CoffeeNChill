using CoffeeNChill.Functions.Models.Orders;
using System.Text.Json;

namespace CoffeeNChill.Functions.DTOs.Orders;

public record OrderStatusResponse(string OrderId, string CustomerName, string Status,
    double TotalPrice, string[] SelectedItemSKUs, DateTimeOffset OrderTimestamp,
    DateTimeOffset LastStatusChange, DateTimeOffset? ReceivedAt, DateTimeOffset? PreparingAt,
    DateTimeOffset? ReadyAt, DateTimeOffset? CollectedAt)
{
    public static OrderStatusResponse From(OrderEntity order) => new(order.RowKey,
        order.CustomerName, order.Status, order.TotalPrice,
        JsonSerializer.Deserialize<string[]>(order.SelectedItemSKUsJson) ?? [],
        order.OrderTimestamp, order.LastStatusChange, order.ReceivedAt,
        order.PreparingAt, order.ReadyAt, order.CollectedAt);
}
