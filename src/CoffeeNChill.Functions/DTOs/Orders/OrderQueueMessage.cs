namespace CoffeeNChill.Functions.DTOs.Orders;

// PascalCase matches the queue contract in the PoE; HTTP responses use camelCase.
public class OrderQueueMessage : CreateOrderRequest
{
    public string? OrderId { get; set; }
    public DateTimeOffset? OrderTimestamp { get; set; }
}
