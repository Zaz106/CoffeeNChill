using CoffeeNChill.Functions.DTOs.Orders;

namespace CoffeeNChill.Functions.Interfaces;

public interface IOrderQueueService
{
    Task SendAsync(OrderQueueMessage message, CancellationToken cancellationToken);
    Task CheckReadyAsync(CancellationToken cancellationToken);
}
