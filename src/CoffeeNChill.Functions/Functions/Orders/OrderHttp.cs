using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using CoffeeNChill.Functions.Services;
using System.Text.Json;

namespace CoffeeNChill.Functions.Functions.Orders;

internal static class OrderHttp
{
    public static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };
    public static ObjectResult Error(int status, string code, string message) => new(new { code, message }) { StatusCode = status };
    public static async Task<T?> ReadAsync<T>(HttpRequest request, CancellationToken ct)
    {
        if (request.ContentLength > OrderValidation.MaxBodyBytes) throw new OrderBodyTooLargeException();
        using var body = new MemoryStream();
        var buffer = new byte[4096];
        int count;
        while ((count = await request.Body.ReadAsync(buffer.AsMemory(), ct)) > 0)
        {
            if (body.Length + count > OrderValidation.MaxBodyBytes) throw new OrderBodyTooLargeException();
            body.Write(buffer, 0, count);
        }
        return JsonSerializer.Deserialize<T>(body.ToArray(), JsonOptions);
    }
}

internal sealed class OrderBodyTooLargeException : Exception;
