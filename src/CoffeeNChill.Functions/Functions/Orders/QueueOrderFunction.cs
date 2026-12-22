using Azure;
using CoffeeNChill.Functions.DTOs.Orders;
using CoffeeNChill.Functions.Interfaces;
using CoffeeNChill.Functions.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace CoffeeNChill.Functions.Functions.Orders;

public class QueueOrderFunction(IOrderQueueService queue, ILogger<QueueOrderFunction> logger)
{
    [Function("QueueOrder")]
    public async Task<IActionResult> Run(
        [HttpTrigger(AuthorizationLevel.Anonymous, "post", Route = "orders/queue")] HttpRequest request,
        FunctionContext context)
    {
        try
        {
            var payload = await OrderHttp.ReadAsync<CreateOrderRequest>(request, context.CancellationToken);
            var error = OrderValidation.Validate(payload);
            if (error is not null) return OrderHttp.Error(400, "invalid_order", error);
            var message = OrderValidation.CreateMessage(payload!, DateTimeOffset.UtcNow);
            await queue.SendAsync(message, context.CancellationToken);
            var statusUrl = $"/api/orders/status/{message.OrderId}";
            request.HttpContext.Response.Headers.Location = statusUrl;
            return new ObjectResult(new { orderId = message.OrderId, orderTimestamp = message.OrderTimestamp,
                status = "Queued", statusUrl }) { StatusCode = 202 };
        }
        catch (OrderBodyTooLargeException) { return OrderHttp.Error(413, "payload_too_large", "Order body must be at most 32 KiB."); }
        catch (JsonException) { return OrderHttp.Error(400, "invalid_json", "The body must contain a valid JSON order."); }
        catch (ArgumentException) { return OrderHttp.Error(413, "payload_too_large", "Encoded order exceeds the queue message limit."); }
        catch (Exception ex) when (StorageFailures.IsUnavailable(ex))
        {
            logger.LogError(ex, "Order submission storage request failed.");
            return OrderHttp.Error(503, "storage_unavailable", "Order storage is unavailable. Please try again.");
        }
    }
}
