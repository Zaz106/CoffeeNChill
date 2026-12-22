using Azure;
using CoffeeNChill.Functions.DTOs.Orders;
using CoffeeNChill.Functions.Interfaces;
using CoffeeNChill.Functions.Models.Orders;
using Microsoft.Extensions.Logging;

namespace CoffeeNChill.Functions.Services;

public class OrderProcessor(IOrderStorageService storage, OrderProcessingOptions options, ILogger<OrderProcessor> logger)
{
    public async Task ProcessAsync(OrderQueueMessage message, CancellationToken cancellationToken)
    {
        var order = await storage.ReceiveAsync(message, cancellationToken);
        logger.LogInformation("Order {OrderId} persisted at {Status}.", order.RowKey, order.Status);
        var conflicts = 0;
        while (OrderStatuses.Next(order.Status) is { } next)
        {
            await Task.Delay(options.StageDelay, cancellationToken);
            try
            {
                order = await storage.AdvanceAsync(order, next, cancellationToken);
                logger.LogInformation("Order {OrderId} advanced to {Status}.", order.RowKey, order.Status);
            }
            catch (RequestFailedException ex) when (ex.Status == 412 && ++conflicts <= 8)
            {
                order = await storage.FindAsync(order.RowKey, cancellationToken)
                    ?? throw new InvalidOperationException("Order disappeared during processing.");
            }
        }
    }
}
