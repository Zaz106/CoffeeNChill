using CoffeeNChill.Functions.DTOs.Orders;
using CoffeeNChill.Functions.Services;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace CoffeeNChill.Functions.Functions.Orders;

public class ProcessOrderQueueFunction(OrderProcessor processor, ILogger<ProcessOrderQueueFunction> logger)
{
    [Function("ProcessOrderQueue")]
    public async Task Run([QueueTrigger(OrderQueueService.QueueName)] string message,
        FunctionContext context)
    {
        try
        {
            var order = JsonSerializer.Deserialize<OrderQueueMessage>(message, OrderHttp.JsonOptions);
            var error = OrderValidation.ValidateMessage(order);
            if (error is not null) throw new InvalidDataException(error);
            await processor.ProcessAsync(order!, context.CancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Order queue processing failed. The host will retry or move the message to the poison queue.");
            throw;
        }
    }
}

