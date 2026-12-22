using CoffeeNChill.Gateway.DTOs.Menu;
using CoffeeNChill.Gateway.Services.Downstream;

namespace CoffeeNChill.Gateway.Mapping;

/// <summary>Maps between gateway DTOs and the Functions' storage-shaped models.</summary>
public static class MenuMappings
{
    /// <summary>Table keys become friendly names: PartitionKey → Category, RowKey → Sku.</summary>
    public static MenuItemResponse ToResponse(this FunctionsMenuItem item) => new()
    {
        Category = item.PartitionKey,
        Sku = item.RowKey,
        Name = item.Name,
        Description = item.Description,
        Price = item.Price,
        IsAvailable = item.IsAvailable
    };

    public static IReadOnlyList<MenuItemResponse> ToResponse(this IEnumerable<FunctionsMenuItem> items) =>
        items.Select(item => item.ToResponse()).ToList();

    public static FunctionsCreateMenuItem ToDownstream(this CreateMenuItemRequest request) => new(
        request.Category.Trim(),
        request.Sku.Trim(),
        request.Name.Trim(),
        request.Description.Trim(),
        request.Price,
        request.IsAvailable);

    public static FunctionsUpdateMenuItem ToDownstream(this UpdateMenuItemRequest request) => new(
        request.Name.Trim(),
        request.Description.Trim(),
        request.Price,
        request.IsAvailable);
}
