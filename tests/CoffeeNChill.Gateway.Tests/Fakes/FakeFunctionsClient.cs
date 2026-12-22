using CoffeeNChill.Gateway.Interfaces;
using CoffeeNChill.Gateway.Services.Downstream;

namespace CoffeeNChill.Gateway.Tests.Fakes;

/// <summary>
/// Stands in for the Azure Functions host. Special values trigger failures:
/// SKU/order id <c>MISSING</c> → downstream 404, <c>BROKEN</c> → downstream 500, <c>OFFLINE</c> → connection failure.
/// </summary>
public sealed class FakeFunctionsClient : IFunctionsClient
{
    private static readonly FunctionsMenuItem Espresso = new("Hot Drinks", "COF-001", "Espresso", "Strong", 28.5, true);

    private static void Trigger(string key)
    {
        if (key == "MISSING") throw new DownstreamException(404, "Menu item not found.");
        if (key == "BROKEN") throw new DownstreamException(500, "boom: internal stack details");
        if (key == "OFFLINE") throw new HttpRequestException("connection refused");
    }

    public Task<IReadOnlyList<FunctionsMenuItem>> GetMenuAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<FunctionsMenuItem>>([Espresso]);

    public Task<IReadOnlyList<FunctionsMenuItem>> GetMenuByCategoryAsync(string category, CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<FunctionsMenuItem>>(category == Espresso.PartitionKey ? [Espresso] : []);

    public Task<FunctionsMenuItem> GetMenuItemAsync(string category, string sku, CancellationToken ct)
    {
        Trigger(sku);
        return Task.FromResult(Espresso with { PartitionKey = category, RowKey = sku });
    }

    public Task<FunctionsMenuItem> CreateMenuItemAsync(FunctionsCreateMenuItem item, CancellationToken ct)
    {
        Trigger(item.SKU);
        return Task.FromResult(new FunctionsMenuItem(item.Category, item.SKU, item.Name, item.Description, item.Price, item.IsAvailable));
    }

    public Task<FunctionsMenuItem> UpdateMenuItemAsync(string category, string sku, FunctionsUpdateMenuItem item, CancellationToken ct)
    {
        Trigger(sku);
        return Task.FromResult(new FunctionsMenuItem(category, sku, item.Name, item.Description, item.Price, item.IsAvailable));
    }

    public Task DeleteMenuItemAsync(string category, string sku, CancellationToken ct)
    {
        Trigger(sku);
        return Task.CompletedTask;
    }

    public Task<FunctionsDocument> UploadDocumentAsync(Stream content, string fileName, string contentType, CancellationToken ct) =>
        Task.FromResult(new FunctionsDocument(fileName, Path.GetExtension(fileName), contentType, content.Length, DateTimeOffset.UtcNow, "staff-docs"));

    public Task<IReadOnlyList<FunctionsDocument>> ListDocumentsAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<FunctionsDocument>>(
            [new FunctionsDocument("sample-recipe.pdf", ".pdf", "application/pdf", 4, DateTimeOffset.UtcNow, "staff-docs")]);

    public Task<DocumentDownload> DownloadDocumentAsync(string fileName, CancellationToken ct)
    {
        Trigger(fileName);
        return Task.FromResult(new DocumentDownload(
            new MemoryStream("%PDF"u8.ToArray()), "application/pdf", fileName, new HttpResponseMessage()));
    }

    public Task DeleteDocumentAsync(string fileName, CancellationToken ct)
    {
        Trigger(fileName);
        return Task.CompletedTask;
    }

    public Task<FunctionsQueuedOrder> QueueOrderAsync(FunctionsOrderRequest order, CancellationToken ct) =>
        Task.FromResult(new FunctionsQueuedOrder("ORD-TEST-1", DateTimeOffset.UtcNow, "Queued", "/api/orders/status/ORD-TEST-1"));

    public Task<FunctionsOrderStatus> GetOrderStatusAsync(string orderId, CancellationToken ct)
    {
        Trigger(orderId);
        return Task.FromResult(Status(orderId, "Received"));
    }

    public Task<FunctionsOrderStatus> UpdateOrderStatusAsync(string orderId, string status, CancellationToken ct)
    {
        Trigger(orderId);
        return Task.FromResult(Status(orderId, status));
    }

    public Task<bool> IsReachableAsync(CancellationToken ct) => Task.FromResult(true);

    private static FunctionsOrderStatus Status(string id, string status) => new(
        id, "Jane", status, 65, ["COF-001"], DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, DateTimeOffset.UtcNow, null, null, null);
}
