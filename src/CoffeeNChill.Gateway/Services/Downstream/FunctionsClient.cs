using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CoffeeNChill.Gateway.Interfaces;

namespace CoffeeNChill.Gateway.Services.Downstream;

/// <summary>Forwards gateway requests to the Azure Functions host over HTTP.</summary>
public sealed class FunctionsClient(HttpClient http) : IFunctionsClient
{
    private const int MaxDetailLength = 500;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static string Seg(string value) => Uri.EscapeDataString(value);

    public Task<IReadOnlyList<FunctionsMenuItem>> GetMenuAsync(CancellationToken ct) =>
        GetListAsync<FunctionsMenuItem>("api/menu", ct);

    public Task<IReadOnlyList<FunctionsMenuItem>> GetMenuByCategoryAsync(string category, CancellationToken ct) =>
        GetListAsync<FunctionsMenuItem>($"api/menu/category/{Seg(category)}", ct);

    public Task<FunctionsMenuItem> GetMenuItemAsync(string category, string sku, CancellationToken ct) =>
        SendAsync<FunctionsMenuItem>(HttpMethod.Get, $"api/menu/items/{Seg(category)}/{Seg(sku)}", null, ct);

    public Task<FunctionsMenuItem> CreateMenuItemAsync(FunctionsCreateMenuItem item, CancellationToken ct) =>
        SendAsync<FunctionsMenuItem>(HttpMethod.Post, "api/menu", JsonContent.Create(item, options: Json), ct);

    public Task<FunctionsMenuItem> UpdateMenuItemAsync(string category, string sku, FunctionsUpdateMenuItem item, CancellationToken ct) =>
        SendAsync<FunctionsMenuItem>(HttpMethod.Put, $"api/menu/items/{Seg(category)}/{Seg(sku)}", JsonContent.Create(item, options: Json), ct);

    public async Task DeleteMenuItemAsync(string category, string sku, CancellationToken ct)
    {
        using var response = await SendRawAsync(HttpMethod.Delete, $"api/menu/items/{Seg(category)}/{Seg(sku)}", null, ct);
        await EnsureSuccessAsync(response, ct);
    }

    public async Task<FunctionsDocument> UploadDocumentAsync(Stream content, string fileName, string contentType, CancellationToken ct)
    {
        using var form = new MultipartFormDataContent();
        var file = new StreamContent(content);
        file.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
        form.Add(file, "file", fileName);
        return await SendAsync<FunctionsDocument>(HttpMethod.Post, "api/documents/upload", form, ct);
    }

    public Task<IReadOnlyList<FunctionsDocument>> ListDocumentsAsync(CancellationToken ct) =>
        GetListAsync<FunctionsDocument>("api/documents", ct);

    public async Task<DocumentDownload> DownloadDocumentAsync(string fileName, CancellationToken ct)
    {
        var response = await SendRawAsync(HttpMethod.Get, $"api/documents/download/{Seg(fileName)}", null, ct,
            HttpCompletionOption.ResponseHeadersRead);
        try
        {
            await EnsureSuccessAsync(response, ct);
            var stream = await response.Content.ReadAsStreamAsync(ct);
            var type = response.Content.Headers.ContentType?.ToString() ?? "application/octet-stream";
            return new DocumentDownload(stream, type, fileName, response);
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    public async Task DeleteDocumentAsync(string fileName, CancellationToken ct)
    {
        using var response = await SendRawAsync(HttpMethod.Delete, $"api/documents/{Seg(fileName)}", null, ct);
        await EnsureSuccessAsync(response, ct);
    }

    public Task<FunctionsQueuedOrder> QueueOrderAsync(FunctionsOrderRequest order, CancellationToken ct) =>
        SendAsync<FunctionsQueuedOrder>(HttpMethod.Post, "api/orders/queue", JsonContent.Create(order, options: Json), ct);

    public Task<FunctionsOrderStatus> GetOrderStatusAsync(string orderId, CancellationToken ct) =>
        SendAsync<FunctionsOrderStatus>(HttpMethod.Get, $"api/orders/status/{Seg(orderId)}", null, ct);

    public Task<FunctionsOrderStatus> UpdateOrderStatusAsync(string orderId, string status, CancellationToken ct) =>
        SendAsync<FunctionsOrderStatus>(HttpMethod.Put, $"api/orders/status/{Seg(orderId)}",
            JsonContent.Create(new { status }, options: Json), ct);

    public async Task<bool> IsReachableAsync(CancellationToken ct)
    {
        try
        {
            using var response = await http.GetAsync("api/tracking", ct);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return false;
        }
    }

    private async Task<IReadOnlyList<T>> GetListAsync<T>(string path, CancellationToken ct) =>
        await SendAsync<List<T>>(HttpMethod.Get, path, null, ct) ?? [];

    private async Task<T> SendAsync<T>(HttpMethod method, string path, HttpContent? body, CancellationToken ct)
    {
        using var response = await SendRawAsync(method, path, body, ct);
        await EnsureSuccessAsync(response, ct);
        var result = await response.Content.ReadFromJsonAsync<T>(Json, ct);
        return result ?? throw new DownstreamException(StatusCodes.Status502BadGateway,
            "The Functions service returned an empty response.");
    }

    private async Task<HttpResponseMessage> SendRawAsync(
        HttpMethod method, string path, HttpContent? body, CancellationToken ct,
        HttpCompletionOption completion = HttpCompletionOption.ResponseContentRead)
    {
        using var request = new HttpRequestMessage(method, path) { Content = body };
        return await http.SendAsync(request, completion, ct);
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken ct)
    {
        if (response.IsSuccessStatusCode) return;
        var detail = await ReadDetailAsync(response, ct);
        throw new DownstreamException((int)response.StatusCode, detail);
    }

    private static async Task<string> ReadDetailAsync(HttpResponseMessage response, CancellationToken ct)
    {
        string text;
        try { text = (await response.Content.ReadAsStringAsync(ct)).Trim(); }
        catch (Exception ex) when (ex is HttpRequestException or IOException) { text = string.Empty; }

        if (text.Length == 0) return response.ReasonPhrase ?? $"Functions returned HTTP {(int)response.StatusCode}.";

        if (text.StartsWith('{'))
        {
            try
            {
                using var doc = JsonDocument.Parse(text);
                foreach (var name in new[] { "error", "message", "detail", "title" })
                {
                    foreach (var prop in doc.RootElement.EnumerateObject())
                    {
                        if (prop.NameEquals(name) || string.Equals(prop.Name, name, StringComparison.OrdinalIgnoreCase))
                        {
                            if (prop.Value.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(prop.Value.GetString()))
                                return Truncate(prop.Value.GetString()!);
                        }
                    }
                }
            }
            catch (JsonException) { /* fall through to raw text */ }
        }

        return Truncate(text);
    }

    private static string Truncate(string value) =>
        value.Length <= MaxDetailLength ? value : value[..MaxDetailLength];
}
