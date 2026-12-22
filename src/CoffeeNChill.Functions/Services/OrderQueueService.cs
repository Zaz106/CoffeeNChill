using Azure.Storage.Queues;
using CoffeeNChill.Functions.DTOs.Orders;
using CoffeeNChill.Functions.Interfaces;
using Microsoft.Extensions.Configuration;
using System.Text;
using System.Text.Json;

namespace CoffeeNChill.Functions.Services;

public class OrderQueueService : IOrderQueueService
{
    public const string QueueName = "order-processing-queue";
    private readonly QueueClient _queue;
    public OrderQueueService(IConfiguration configuration)
    {
        var options = new QueueClientOptions { MessageEncoding = QueueMessageEncoding.Base64 };
        options.Retry.MaxRetries = 2;
        options.Retry.NetworkTimeout = TimeSpan.FromSeconds(5);
        _queue = new QueueClient(configuration["AzureWebJobsStorage"]
            ?? throw new InvalidOperationException("AzureWebJobsStorage is missing."), QueueName, options);
    }
    public async Task CheckReadyAsync(CancellationToken cancellationToken)
    {
        await _queue.CreateIfNotExistsAsync(cancellationToken: cancellationToken);
        await _queue.GetPropertiesAsync(cancellationToken);
    }
    public async Task SendAsync(OrderQueueMessage message, CancellationToken cancellationToken)
    {
        var json = JsonSerializer.Serialize(message);
        if (((Encoding.UTF8.GetByteCount(json) + 2L) / 3L) * 4L > 65536)
            throw new ArgumentException("Encoded order exceeds the queue message limit.");
        await _queue.CreateIfNotExistsAsync(cancellationToken: cancellationToken);
        await _queue.SendMessageAsync(json, cancellationToken);
    }
}
