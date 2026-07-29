using MassTransit;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Order.API.Contracts.Requests;
using Order.API.Contracts.Responses;
using Order.API.Data;
using Order.API.Models;
using Order.API.Models.Enums;
using Shared.Contracts.Events;

namespace Order.API.Controllers;

[ApiController]
[Route("orders")]
public class OrdersController(OrderDbContext db, IPublishEndpoint publishEndpoint, ILogger<OrdersController> logger)
    : ControllerBase
{
    // -----------------------------------------------------------------------
    // POST /orders
    // Creates a new order, saves it to THIS service's DB, then publishes
    // an OrderPlaced event to RabbitMQ. Inventory & Notification will react.
    // -----------------------------------------------------------------------
    [HttpPost]
    public async Task<ActionResult<OrderResponse>> CreateOrder(
        [FromBody] CreateOrderRequest request,
        CancellationToken ct)
    {
        // 1. Validate basic input
        if (request.Quantity <= 0)
            return BadRequest("Quantity must be greater than zero.");

        // 2. Create the order entity and persist it to Order.API's own DB
        var order = new Models.Order
        {
            CustomerEmail = request.CustomerEmail,
            CustomerPhone = request.CustomerPhone,
            CustomerName  = request.CustomerName,
            ProductId     = request.ProductId,
            Quantity      = request.Quantity,
            TotalAmount   = request.TotalAmount,
            Status        = OrderStatus.Pending,
            PlacedAt      = DateTime.UtcNow
        };

        db.Orders.Add(order);
        await db.SaveChangesAsync(ct);

        logger.LogInformation(
            "Order {OrderId} created for customer {CustomerEmail}. Saved to Order.API DB.",
            order.Id, order.CustomerEmail);

        // 3. Publish the OrderPlaced event to RabbitMQ.
        //    MassTransit handles the connection, serialization, and routing.
        //    Inventory.API and Notification.API are subscribed and will
        //    independently receive this event; they do not know about each other.
        var orderPlacedEvent = new OrderPlaced
        {
            OrderId       = order.Id,
            CustomerEmail = order.CustomerEmail,
            CustomerPhone = order.CustomerPhone,
            CustomerName  = order.CustomerName,
            ProductId     = order.ProductId,
            Quantity      = order.Quantity,
            TotalAmount   = order.TotalAmount,
            PlacedAt      = order.PlacedAt
        };

        await publishEndpoint.Publish(orderPlacedEvent, ct);

        logger.LogInformation(
            "OrderPlaced event published to RabbitMQ for Order {OrderId}. " +
            "Inventory and Notification services will pick this up asynchronously.",
            order.Id);

        return CreatedAtAction(nameof(GetOrder), new { id = order.Id }, ToResponse(order));
    }

    // -----------------------------------------------------------------------
    // GET /orders/{id}
    // -----------------------------------------------------------------------
    [HttpGet("{id:guid}")]
    public async Task<ActionResult<OrderResponse>> GetOrder(Guid id, CancellationToken ct)
    {
        var order = await db.Orders.FindAsync([id], ct);
        if (order is null)
            return NotFound($"Order {id} not found.");

        return Ok(ToResponse(order));
    }

    // -----------------------------------------------------------------------
    // GET /orders
    // -----------------------------------------------------------------------
    [HttpGet]
    public async Task<ActionResult<List<OrderResponse>>> GetAllOrders(CancellationToken ct)
    {
        var orders = await db.Orders
            .OrderByDescending(o => o.PlacedAt)
            .Select(o => ToResponse(o))
            .ToListAsync(ct);

        return Ok(orders);
    }

    private static OrderResponse ToResponse(Models.Order o) => new(
        o.Id, o.CustomerName, o.CustomerEmail, o.CustomerPhone,
        o.ProductId, o.Quantity, o.TotalAmount, o.Status.ToString(), o.PlacedAt);
}
