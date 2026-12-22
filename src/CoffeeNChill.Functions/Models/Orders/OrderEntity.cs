using Azure;
using Azure.Data.Tables;

namespace CoffeeNChill.Functions.Models.Orders;

public class OrderEntity : ITableEntity
{
    public string PartitionKey { get; set; } = "";
    public string RowKey { get; set; } = "";
    public DateTimeOffset? Timestamp { get; set; }
    public ETag ETag { get; set; }
    public string CustomerName { get; set; } = "";
    public string SelectedItemSKUsJson { get; set; } = "[]";
    public double TotalPrice { get; set; }
    public DateTimeOffset OrderTimestamp { get; set; }
    public string Status { get; set; } = OrderStatuses.Received;
    public DateTimeOffset LastStatusChange { get; set; }
    public DateTimeOffset? ReceivedAt { get; set; }
    public DateTimeOffset? PreparingAt { get; set; }
    public DateTimeOffset? ReadyAt { get; set; }
    public DateTimeOffset? CollectedAt { get; set; }
}
