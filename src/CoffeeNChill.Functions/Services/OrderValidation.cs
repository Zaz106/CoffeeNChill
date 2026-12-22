using CoffeeNChill.Functions.DTOs.Orders;
using System.Globalization;

namespace CoffeeNChill.Functions.Services;

public static class OrderValidation
{
    public const int MaxBodyBytes = 32 * 1024;
    public static string? Validate(CreateOrderRequest? request)
    {
        if (request is null) return "A JSON order is required.";
        if (string.IsNullOrWhiteSpace(request.CustomerName) || request.CustomerName.Trim().Length > 100)
            return "CustomerName must contain 1 to 100 characters.";
        if (request.SelectedItemSKUs is not { Length: >= 1 and <= 50 })
            return "SelectedItemSKUs must contain 1 to 50 items.";
        if (request.SelectedItemSKUs.Any(s => string.IsNullOrWhiteSpace(s) || s.Trim().Length > 64))
            return "Each SKU must contain 1 to 64 characters.";
        if (request.SelectedItemSKUs.Select(s => s.Trim()).Distinct(StringComparer.Ordinal).Count() != request.SelectedItemSKUs.Length)
            return "Duplicate SKUs are not supported; submit each SKU once.";
        if (request.TotalPrice is null or < 0) return "TotalPrice is required and must be non-negative.";
        return null;
    }

    public static bool IsValidId(string? id) => !string.IsNullOrWhiteSpace(id) && id.Length <= 128
        && id == id.Trim() && !id.Any(c => char.IsControl(c) || c is '/' or '\\' or '#' or '?');

    public static string? ValidateMessage(OrderQueueMessage? message)
    {
        var error = Validate(message);
        if (error is not null) return error;
        if (!IsValidId(message!.OrderId)) return "OrderId is missing or invalid.";
        if (message.OrderTimestamp is null || message.OrderTimestamp.Value.Year < 1601)
            return "OrderTimestamp must be a valid storage-compatible UTC timestamp.";
        var embedded = DateFromGeneratedId(message.OrderId!);
        if (embedded is not null && embedded != OrderDate(message.OrderTimestamp.Value))
            return "Order ID date does not match OrderTimestamp.";
        return null;
    }

    public static string OrderDate(DateTimeOffset timestamp) => timestamp.UtcDateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    public static string? DateFromGeneratedId(string id)
    {
        if (id.Length != 45 || !id.StartsWith("ORD-", StringComparison.Ordinal) || id[12] != '-'
            || !Guid.TryParseExact(id[13..], "N", out _)) return null;
        return DateTime.TryParseExact(id.Substring(4, 8), "yyyyMMdd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var date) ? date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : null;
    }

    public static OrderQueueMessage CreateMessage(CreateOrderRequest request, DateTimeOffset now) => new()
    {
        OrderId = $"ORD-{now.UtcDateTime:yyyyMMdd}-{Guid.NewGuid():N}",
        OrderTimestamp = now.ToUniversalTime(), CustomerName = request.CustomerName!.Trim(),
        SelectedItemSKUs = request.SelectedItemSKUs!.Select(s => s.Trim()).ToArray(), TotalPrice = request.TotalPrice
    };
}
