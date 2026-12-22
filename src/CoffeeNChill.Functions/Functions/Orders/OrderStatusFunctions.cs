using Azure;
using CoffeeNChill.Functions.DTOs.Orders;
using CoffeeNChill.Functions.Interfaces;
using CoffeeNChill.Functions.Models.Orders;
using CoffeeNChill.Functions.Services;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace CoffeeNChill.Functions.Functions.Orders;

public class OrderStatusFunctions(IOrderStorageService storage, ILogger<OrderStatusFunctions> logger)
{
    public class UpdateStatusRequest { public string? Status { get; set; } }

    [Function("GetOrderStatus")]
    public async Task<IActionResult> Get(
        [HttpTrigger(AuthorizationLevel.Anonymous, "get", Route = "orders/status/{orderId}")] HttpRequest request,
        string orderId, FunctionContext context)
    {
        if (!OrderValidation.IsValidId(orderId)) return OrderHttp.Error(400, "invalid_order_id", "Order ID is invalid.");
        try
        {
            var order = await storage.FindAsync(orderId, context.CancellationToken);
            return order is null ? OrderHttp.Error(404, "order_not_found", "Order was not found or is still waiting to be processed.")
                : new OkObjectResult(OrderStatusResponse.From(order));
        }
        catch (Exception ex) when (StorageFailures.IsUnavailable(ex)) { return Unavailable(ex); }
    }

    [Function("UpdateOrderStatus")]
    public async Task<IActionResult> Update(
        [HttpTrigger(AuthorizationLevel.Anonymous, "put", Route = "orders/status/{orderId}")] HttpRequest request,
        string orderId, FunctionContext context)
    {
        if (!OrderValidation.IsValidId(orderId)) return OrderHttp.Error(400, "invalid_order_id", "Order ID is invalid.");
        try
        {
            var body = await OrderHttp.ReadAsync<UpdateStatusRequest>(request, context.CancellationToken);
            if (!OrderStatuses.IsValid(body?.Status)) return OrderHttp.Error(400, "invalid_status", "Status must be Received, Preparing, Ready or Collected.");
            var order = await storage.FindAsync(orderId, context.CancellationToken);
            if (order is null) return OrderHttp.Error(404, "order_not_found", "Order was not found.");
            if (OrderStatuses.Next(order.Status) != body!.Status)
                return OrderHttp.Error(409, "invalid_transition", "Only the next stage is permitted; repeats, skips and reversals are rejected.");
            return new OkObjectResult(OrderStatusResponse.From(await storage.AdvanceAsync(order, body.Status!, context.CancellationToken)));
        }
        catch (OrderBodyTooLargeException) { return OrderHttp.Error(413, "payload_too_large", "Request body must be at most 32 KiB."); }
        catch (JsonException) { return OrderHttp.Error(400, "invalid_json", "The body must contain valid JSON."); }
        catch (RequestFailedException ex) when (ex.Status == 412) { return OrderHttp.Error(409, "concurrent_update", "Order changed during the update; refresh its status."); }
        catch (Exception ex) when (StorageFailures.IsUnavailable(ex)) { return Unavailable(ex); }
    }

    private ObjectResult Unavailable(Exception ex)
    {
        logger.LogError(ex, "Order status storage request failed.");
        return OrderHttp.Error(503, "storage_unavailable", "Order storage is unavailable. Please try again.");
    }
}
