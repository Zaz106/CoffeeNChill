namespace CoffeeNChill.Functions.DTOs.Orders;

public class CreateOrderRequest
{
    public string? CustomerName { get; set; }
    public string[]? SelectedItemSKUs { get; set; }
    public decimal? TotalPrice { get; set; }
}
