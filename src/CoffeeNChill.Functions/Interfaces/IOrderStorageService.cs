using CoffeeNChill.Functions.DTOs.Orders;
using CoffeeNChill.Functions.Models.Orders;

namespace CoffeeNChill.Functions.Interfaces;

public interface IOrderStorageService
{
    Task<OrderEntity> ReceiveAsync(OrderQueueMessage message, CancellationToken cancellationToken);
    Task<OrderEntity?> FindAsync(string orderId, CancellationToken cancellationToken);
    Task<OrderEntity> AdvanceAsync(OrderEntity order, string nextStatus, CancellationToken cancellationToken);
    Task CheckReadyAsync(CancellationToken cancellationToken);
}
