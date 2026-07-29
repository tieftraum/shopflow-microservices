using Order.API.Models.Enums;

namespace Order.API.Models;

/// <summary>
/// The Order entity - lives ONLY in Order.API's own SQLite database.
/// Inventory.API and Notification.API never read this table directly.
/// Instead they receive data via the OrderPlaced event message.
/// </summary>
public class Order
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string CustomerEmail { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public string ProductId { get; set; } = string.Empty;
    public int Quantity { get; set; }
    public decimal TotalAmount { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public DateTime PlacedAt { get; set; } = DateTime.UtcNow;
}
