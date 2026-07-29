namespace Shared.Contracts.Events;

/// <summary>
/// Event published by Order.API to RabbitMQ after a new order is saved.
/// Both Inventory.API and Notification.API subscribe to this event.
///
/// This is the ONLY data shared between services — no shared database,
/// no direct HTTP calls between consumers. The event is the contract.
/// </summary>
public record OrderPlaced
{
    /// <summary>Unique order identifier (same as what's stored in Order.API's DB).</summary>
    public Guid OrderId { get; init; }

    /// <summary>Customer's email — used by Notification.API to send confirmation.</summary>
    public string CustomerEmail { get; init; } = string.Empty;

    /// <summary>Customer's phone — used by Notification.API to send SMS.</summary>
    public string CustomerPhone { get; init; } = string.Empty;

    /// <summary>Customer's name — used in notification messages.</summary>
    public string CustomerName { get; init; } = string.Empty;

    /// <summary>The product ordered — used by Inventory.API to decrement stock.</summary>
    public string ProductId { get; init; } = string.Empty;

    /// <summary>How many units were ordered.</summary>
    public int Quantity { get; init; }

    /// <summary>Total price at the time of order.</summary>
    public decimal TotalAmount { get; init; }

    /// <summary>When the order was placed (UTC).</summary>
    public DateTime PlacedAt { get; init; }
}
