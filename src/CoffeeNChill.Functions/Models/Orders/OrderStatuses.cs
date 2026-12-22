namespace CoffeeNChill.Functions.Models.Orders;

public static class OrderStatuses
{
    public const string Received = "Received";
    public const string Preparing = "Preparing";
    public const string Ready = "Ready";
    public const string Collected = "Collected";
    public static bool IsValid(string? value) => value is Received or Preparing or Ready or Collected;
    public static string? Next(string value) => value switch
    {
        Received => Preparing, Preparing => Ready, Ready => Collected, Collected => null,
        _ => throw new InvalidOperationException("Stored order status is invalid.")
    };
}
