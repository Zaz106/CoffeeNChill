namespace CoffeeNChill.Gateway.Services.Downstream;

// Shapes exchanged with the Azure Functions host. They mirror the Functions' JSON
// and are never returned to API clients: controllers map them to gateway DTOs.

/// <summary>Menu entity as returned by the Functions (table keys: category / SKU).</summary>
public sealed record FunctionsMenuItem(
    string PartitionKey,
    string RowKey,
    string Name,
    string Description,
    double Price,
    bool IsAvailable);

/// <summary>Body sent to the Functions to create a menu item.</summary>
public sealed record FunctionsCreateMenuItem(
    string Category,
    string SKU,
    string Name,
    string Description,
    double Price,
    bool IsAvailable);

/// <summary>Body sent to the Functions to update a menu item.</summary>
public sealed record FunctionsUpdateMenuItem(
    string Name,
    string Description,
    double Price,
    bool IsAvailable);

/// <summary>Staff document metadata as returned by the Functions.</summary>
public sealed record FunctionsDocument(
    string FileName,
    string FileExtension,
    string ContentType,
    long FileSize,
    DateTimeOffset UploadedOn,
    string ContainerName);

/// <summary>Order body sent to the Functions queue producer.</summary>
public sealed record FunctionsOrderRequest(
    string CustomerName,
    string[] SelectedItemSKUs,
    double TotalPrice);

/// <summary>Acknowledgement returned by the Functions queue producer.</summary>
public sealed record FunctionsQueuedOrder(
    string OrderId,
    DateTimeOffset OrderTimestamp,
    string Status,
    string StatusUrl);

/// <summary>Order lifecycle record returned by the Functions.</summary>
public sealed record FunctionsOrderStatus(
    string OrderId,
    string CustomerName,
    string Status,
    double TotalPrice,
    string[] SelectedItemSKUs,
    DateTimeOffset OrderTimestamp,
    DateTimeOffset LastStatusChange,
    DateTimeOffset? ReceivedAt,
    DateTimeOffset? PreparingAt,
    DateTimeOffset? ReadyAt,
    DateTimeOffset? CollectedAt);

/// <summary>A streamed document. Dispose to release the downstream connection.</summary>
public sealed class DocumentDownload(Stream content, string contentType, string fileName, HttpResponseMessage response) : IDisposable
{
    public Stream Content { get; } = content;

    public string ContentType { get; } = contentType;

    public string FileName { get; } = fileName;

    public void Dispose()
    {
        Content.Dispose();
        response.Dispose();
    }
}
