using CoffeeNChill.Gateway.Services.Downstream;

namespace CoffeeNChill.Gateway.Interfaces;

/// <summary>Typed client for the CoffeeNChill Azure Functions host.</summary>
public interface IFunctionsClient
{
    Task<IReadOnlyList<FunctionsMenuItem>> GetMenuAsync(CancellationToken ct);

    Task<IReadOnlyList<FunctionsMenuItem>> GetMenuByCategoryAsync(string category, CancellationToken ct);

    Task<FunctionsMenuItem> GetMenuItemAsync(string category, string sku, CancellationToken ct);

    Task<FunctionsMenuItem> CreateMenuItemAsync(FunctionsCreateMenuItem item, CancellationToken ct);

    Task<FunctionsMenuItem> UpdateMenuItemAsync(string category, string sku, FunctionsUpdateMenuItem item, CancellationToken ct);

    Task DeleteMenuItemAsync(string category, string sku, CancellationToken ct);

    Task<FunctionsDocument> UploadDocumentAsync(Stream content, string fileName, string contentType, CancellationToken ct);

    Task<IReadOnlyList<FunctionsDocument>> ListDocumentsAsync(CancellationToken ct);

    Task<DocumentDownload> DownloadDocumentAsync(string fileName, CancellationToken ct);

    Task DeleteDocumentAsync(string fileName, CancellationToken ct);

    Task<FunctionsQueuedOrder> QueueOrderAsync(FunctionsOrderRequest order, CancellationToken ct);

    Task<FunctionsOrderStatus> GetOrderStatusAsync(string orderId, CancellationToken ct);

    Task<FunctionsOrderStatus> UpdateOrderStatusAsync(string orderId, string status, CancellationToken ct);

    /// <summary>True when the Functions host answers HTTP requests.</summary>
    Task<bool> IsReachableAsync(CancellationToken ct);
}
