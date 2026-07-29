using Inventory.API.Data;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Shared.Contracts.Events;

namespace Inventory.API.Consumers;

/// <summary>
/// Listens for OrderPlaced events from RabbitMQ and decrements stock.
///
/// HOW IT WORKS:
/// 1. Order.API publishes OrderPlaced to RabbitMQ
/// 2. MassTransit routes it to this consumer's queue (auto-created)
/// 3. This consumer updates Inventory.API's OWN database
/// 4. Order.API has NO idea this happened — completely decoupled
///
/// If Inventory.API is down when the event is published, RabbitMQ holds
/// the message until the service comes back up (durable queues).
/// </summary>
public class OrderPlacedConsumer(InventoryDbContext db, ILogger<OrderPlacedConsumer> logger)
    : IConsumer<OrderPlaced>
{
    public async Task Consume(ConsumeContext<OrderPlaced> context)
    {
        var evt = context.Message;

        logger.LogInformation(
            "📦 [Inventory] Received OrderPlaced event for Order {OrderId}. " +
            "Product: {ProductId}, Quantity: {Quantity}",
            evt.OrderId, evt.ProductId, evt.Quantity);

        var item = await db.InventoryItems.FindAsync(evt.ProductId);

        if (item is null)
        {
            logger.LogWarning(
                "⚠️  [Inventory] Product {ProductId} not found in inventory. " +
                "Cannot decrement stock for Order {OrderId}.",
                evt.ProductId, evt.OrderId);
            return;
        }

        if (item.Stock < evt.Quantity)
        {
            logger.LogWarning(
                "⚠️  [Inventory] Insufficient stock for Product {ProductId}. " +
                "Available: {Stock}, Requested: {Quantity}. Order {OrderId} may need manual review.",
                evt.ProductId, item.Stock, evt.Quantity, evt.OrderId);
            // In a real system, you'd publish a StockInsufficient event here
            return;
        }

        // Decrement the stock in Inventory.API's own database
        item.Stock -= evt.Quantity;
        item.LastUpdated = DateTime.UtcNow;

        await db.SaveChangesAsync(context.CancellationToken);

        logger.LogInformation(
            "✅ [Inventory] Stock updated for Product {ProductId}. " +
            "Decremented by {Quantity}. New stock: {NewStock}. Order {OrderId} processed.",
            evt.ProductId, evt.Quantity, item.Stock, evt.OrderId);
    }
}
