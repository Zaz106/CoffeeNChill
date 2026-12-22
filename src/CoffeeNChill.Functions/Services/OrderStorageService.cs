using Azure;
using Azure.Data.Tables;
using CoffeeNChill.Functions.DTOs.Orders;
using CoffeeNChill.Functions.Interfaces;
using CoffeeNChill.Functions.Models.Orders;
using Microsoft.Extensions.Configuration;
using System.Text.Json;

namespace CoffeeNChill.Functions.Services;

public class OrderStorageService : IOrderStorageService
{
    private readonly TableClient _orders;
    private readonly TableClient _lookup;
    private readonly SemaphoreSlim _initialization = new(1, 1);
    private bool _initialized;
    public OrderStorageService(IConfiguration configuration)
    {
        var connection = configuration["AzureWebJobsStorage"] ?? throw new InvalidOperationException("AzureWebJobsStorage is missing.");
        var options = new TableClientOptions();
        options.Retry.MaxRetries = 2;
        options.Retry.NetworkTimeout = TimeSpan.FromSeconds(5);
        _orders = new TableClient(connection, "Orders", options);
        _lookup = new TableClient(connection, "OrderLookup", options);
    }
    private async Task InitializeAsync(CancellationToken ct)
    {
        await _initialization.WaitAsync(ct);
        try
        {
            if (_initialized) return;
            await _orders.CreateIfNotExistsAsync(ct);
            await _lookup.CreateIfNotExistsAsync(ct);
            _initialized = true;
        }
        finally { _initialization.Release(); }
    }
    public async Task CheckReadyAsync(CancellationToken cancellationToken)
    {
        await InitializeAsync(cancellationToken);
        // Real service reads also detect an emulator outage after initialization.
        await _orders.GetEntityIfExistsAsync<OrderEntity>("health", "health", cancellationToken: cancellationToken);
        await _lookup.GetEntityIfExistsAsync<TableEntity>("health", "health", cancellationToken: cancellationToken);
    }
    public async Task<OrderEntity?> FindAsync(string orderId, CancellationToken cancellationToken)
    {
        await InitializeAsync(cancellationToken);
        var index = await _lookup.GetEntityIfExistsAsync<TableEntity>("Orders", orderId, cancellationToken: cancellationToken);
        string? date = index.HasValue ? index.Value!.GetString("OrderDate") : OrderValidation.DateFromGeneratedId(orderId);
        if (date is null) return null;
        var result = await _orders.GetEntityIfExistsAsync<OrderEntity>(date, orderId, cancellationToken: cancellationToken);
        return result.HasValue ? result.Value : null;
    }
    public async Task<OrderEntity> ReceiveAsync(OrderQueueMessage message, CancellationToken cancellationToken)
    {
        var error = OrderValidation.ValidateMessage(message);
        if (error is not null) throw new InvalidDataException(error);
        await InitializeAsync(cancellationToken);
        var knownIndex = await _lookup.GetEntityIfExistsAsync<TableEntity>("Orders", message.OrderId!, cancellationToken: cancellationToken);
        if (knownIndex.HasValue && knownIndex.Value!.GetString("OrderDate") != OrderValidation.OrderDate(message.OrderTimestamp!.Value))
            throw new InvalidDataException("OrderId is already associated with another date.");
        var now = DateTimeOffset.UtcNow;
        var order = new OrderEntity
        {
            PartitionKey = OrderValidation.OrderDate(message.OrderTimestamp!.Value), RowKey = message.OrderId!,
            CustomerName = message.CustomerName!.Trim(),
            SelectedItemSKUsJson = JsonSerializer.Serialize(message.SelectedItemSKUs!.Select(s => s.Trim()).ToArray()),
            TotalPrice = (double)message.TotalPrice!.Value, OrderTimestamp = message.OrderTimestamp.Value.ToUniversalTime(),
            Status = OrderStatuses.Received, ReceivedAt = now, LastStatusChange = now
        };
        try { await _orders.AddEntityAsync(order, cancellationToken); }
        catch (RequestFailedException ex) when (ex.Status == 409)
        {
            var existing = (await _orders.GetEntityAsync<OrderEntity>(order.PartitionKey, order.RowKey, cancellationToken: cancellationToken)).Value;
            if (existing.CustomerName != order.CustomerName || existing.TotalPrice != order.TotalPrice
                || existing.OrderTimestamp != order.OrderTimestamp || existing.SelectedItemSKUsJson != order.SelectedItemSKUsJson)
                throw new InvalidDataException("Duplicate OrderId has conflicting payload details.");
        }
        // Separate table writes are repairable: a retry always ensures the index, even after Collected.
        var lookup = new TableEntity("Orders", order.RowKey) { ["OrderDate"] = order.PartitionKey };
        try { await _lookup.AddEntityAsync(lookup, cancellationToken); }
        catch (RequestFailedException ex) when (ex.Status == 409)
        {
            var existing = (await _lookup.GetEntityAsync<TableEntity>("Orders", order.RowKey, cancellationToken: cancellationToken)).Value;
            if (existing.GetString("OrderDate") != order.PartitionKey)
                throw new InvalidDataException("OrderId is already associated with another date.");
        }
        return (await _orders.GetEntityAsync<OrderEntity>(order.PartitionKey, order.RowKey, cancellationToken: cancellationToken)).Value;
    }
    public async Task<OrderEntity> AdvanceAsync(OrderEntity order, string nextStatus, CancellationToken cancellationToken)
    {
        if (OrderStatuses.Next(order.Status) != nextStatus)
            throw new InvalidOperationException("Only the next order status is permitted.");
        var now = DateTimeOffset.UtcNow;
        var patch = new TableEntity(order.PartitionKey, order.RowKey)
        {
            ["Status"] = nextStatus, ["LastStatusChange"] = now, [nextStatus + "At"] = now
        };
        await _orders.UpdateEntityAsync(patch, order.ETag, TableUpdateMode.Merge, cancellationToken);
        return (await _orders.GetEntityAsync<OrderEntity>(order.PartitionKey, order.RowKey, cancellationToken: cancellationToken)).Value;
    }
}
