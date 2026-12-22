using CoffeeNChill.Gateway.DTOs.Orders;
using CoffeeNChill.Gateway.Interfaces;
using CoffeeNChill.Gateway.Services.Downstream;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace CoffeeNChill.Gateway.Controllers;

/// <summary>Order placement and tracking. Students order anonymously; staff advance order status.</summary>
[ApiController]
[Route("api/orders")]
[Authorize]
public class OrdersController(IFunctionsClient functions) : ControllerBase
{
    /// <summary>Places an order on the processing queue.</summary>
    /// <remarks>
    /// Public: no token required. The call returns immediately with <c>202 Accepted</c>;
    /// a background function creates the order record and moves it through
    /// Received → Preparing → Ready → Collected. Poll <c>statusUrl</c> to follow it.
    /// </remarks>
    /// <param name="request">Customer name, item SKUs and declared total.</param>
    /// <response code="202">Order accepted onto the queue.</response>
    /// <response code="400">Validation failed.</response>
    /// <response code="503">Queue storage is unavailable.</response>
    [HttpPost("queue")]
    [AllowAnonymous]
    [ProducesResponseType<QueuedOrderResponse>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<QueuedOrderResponse>> Queue(CreateOrderRequest request, CancellationToken ct)
    {
        var order = new FunctionsOrderRequest(
            request.CustomerName.Trim(),
            request.SelectedItemSKUs.Select(s => s.Trim()).ToArray(),
            request.TotalPrice!.Value);

        var queued = QueuedOrderResponse.From(await functions.QueueOrderAsync(order, ct));
        return Accepted(queued.StatusUrl, queued);
    }

    /// <summary>Gets the current status of an order.</summary>
    /// <remarks>Public: no token required. May return 404 for a few seconds after placing an order.</remarks>
    /// <param name="orderId">The order id returned when the order was placed.</param>
    /// <response code="200">The order and its stage timestamps.</response>
    /// <response code="404">Order not found or still waiting to be processed.</response>
    [HttpGet("status/{orderId}")]
    [AllowAnonymous]
    [ProducesResponseType<OrderStatusResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<OrderStatusResponse>> GetStatus(string orderId, CancellationToken ct) =>
        Ok(OrderStatusResponse.From(await functions.GetOrderStatusAsync(orderId, ct)));

    /// <summary>Advances an order to its next stage.</summary>
    /// <remarks>
    /// Requires the <c>Admin</c> or <c>Staff</c> role. Only the next stage is allowed;
    /// repeating, skipping or reversing a stage returns 409.
    /// </remarks>
    /// <param name="orderId">The order id.</param>
    /// <param name="request">The target stage.</param>
    /// <response code="200">The updated order.</response>
    /// <response code="400">Invalid status value.</response>
    /// <response code="401">Missing or invalid token.</response>
    /// <response code="403">The caller's role may not update orders.</response>
    /// <response code="404">Order not found.</response>
    /// <response code="409">Not the next stage, or the order changed concurrently.</response>
    [HttpPut("status/{orderId}")]
    [Authorize(Roles = "Admin,Staff")]
    [ProducesResponseType<OrderStatusResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<OrderStatusResponse>> UpdateStatus(
        string orderId, UpdateOrderStatusRequest request, CancellationToken ct) =>
        Ok(OrderStatusResponse.From(await functions.UpdateOrderStatusAsync(orderId, request.Status, ct)));
}
