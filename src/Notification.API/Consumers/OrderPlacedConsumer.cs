using MassTransit;
using Notification.API.Data;
using Notification.API.Models;
using Notification.API.Models.Enums;
using Notification.API.Services.Abstractions;
using Shared.Contracts.Events;

namespace Notification.API.Consumers;

/// <summary>
/// Listens for OrderPlaced events from RabbitMQ and sends Email + SMS notifications.
///
/// HOW IT WORKS:
/// 1. Order.API publishes OrderPlaced to RabbitMQ
/// 2. MassTransit routes it to this consumer's dedicated queue
/// 3. We send Email and SMS (both simulated here)
/// 4. We record the notification in THIS service's own database
///
/// DECOUPLING: This service has NO knowledge of Order.API's internals.
/// It only knows about the OrderPlaced event shape (from Shared.Contracts).
///
/// RELIABILITY: If this service is down when the event is published,
/// RabbitMQ holds the message. When the service restarts, it processes
/// all queued messages — no notifications are lost.
/// </summary>
public class OrderPlacedConsumer(
    IEmailSender emailSender,
    ISmsSender smsSender,
    NotificationDbContext db,
    ILogger<OrderPlacedConsumer> logger) : IConsumer<OrderPlaced>
{
    public async Task Consume(ConsumeContext<OrderPlaced> context)
    {
        var evt = context.Message;

        logger.LogInformation(
            "🔔 [Notification] Received OrderPlaced event for Order {OrderId}. " +
            "Sending notifications to {CustomerName}...",
            evt.OrderId, evt.CustomerName);

        // ── Send Email Confirmation ──────────────────────────────────────────
        await SendEmailNotification(evt, context.CancellationToken);

        // ── Send SMS Notification ────────────────────────────────────────────
        await SendSmsNotification(evt, context.CancellationToken);

        logger.LogInformation(
            "✅ [Notification] All notifications sent for Order {OrderId}.", evt.OrderId);
    }

    // ────────────────────────────────────────────────────────────────────────
    private async Task SendEmailNotification(OrderPlaced evt, CancellationToken ct)
    {
        var subject = $"Order Confirmation #{evt.OrderId.ToString()[..8].ToUpper()}";
        var body =
            $"Hi {evt.CustomerName},\n\n" +
            $"Thank you for your order! Here are the details:\n\n" +
            $"  Order ID:   {evt.OrderId}\n" +
            $"  Product:    {evt.ProductId}\n" +
            $"  Quantity:   {evt.Quantity}\n" +
            $"  Total:      ${evt.TotalAmount:F2}\n" +
            $"  Placed At:  {evt.PlacedAt:yyyy-MM-dd HH:mm} UTC\n\n" +
            $"We'll notify you when your order ships.\n\n" +
            $"Thanks,\nThe Shop Team";

        try
        {
            await emailSender.SendAsync(evt.CustomerEmail, evt.CustomerName, subject, body);

            await db.Notifications.AddAsync(new NotificationRecord
            {
                OrderId        = evt.OrderId,
                RecipientEmail = evt.CustomerEmail,
                RecipientPhone = evt.CustomerPhone,
                CustomerName   = evt.CustomerName,
                Type           = NotificationType.Email,
                Message        = $"Subject: {subject}\n{body}",
                Status         = NotificationStatus.Sent,
                SentAt         = DateTime.UtcNow
            }, ct);

            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "❌ [Notification] Failed to send email for Order {OrderId}", evt.OrderId);

            await db.Notifications.AddAsync(new NotificationRecord
            {
                OrderId        = evt.OrderId,
                RecipientEmail = evt.CustomerEmail,
                RecipientPhone = evt.CustomerPhone,
                CustomerName   = evt.CustomerName,
                Type           = NotificationType.Email,
                Message        = $"FAILED: {ex.Message}",
                Status         = NotificationStatus.Failed,
                SentAt         = DateTime.UtcNow
            }, ct);

            await db.SaveChangesAsync(ct);
        }
    }

    // ────────────────────────────────────────────────────────────────────────
    private async Task SendSmsNotification(OrderPlaced evt, CancellationToken ct)
    {
        var smsMessage =
            $"Hi {evt.CustomerName}! Your order #{evt.OrderId.ToString()[..8].ToUpper()} " +
            $"for {evt.Quantity}x {evt.ProductId} (${evt.TotalAmount:F2}) has been placed. " +
            $"We'll keep you updated!";

        try
        {
            await smsSender.SendAsync(evt.CustomerPhone, smsMessage);

            await db.Notifications.AddAsync(new NotificationRecord
            {
                OrderId        = evt.OrderId,
                RecipientEmail = evt.CustomerEmail,
                RecipientPhone = evt.CustomerPhone,
                CustomerName   = evt.CustomerName,
                Type           = NotificationType.Sms,
                Message        = smsMessage,
                Status         = NotificationStatus.Sent,
                SentAt         = DateTime.UtcNow
            }, ct);

            await db.SaveChangesAsync(ct);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "❌ [Notification] Failed to send SMS for Order {OrderId}", evt.OrderId);

            await db.Notifications.AddAsync(new NotificationRecord
            {
                OrderId        = evt.OrderId,
                RecipientEmail = evt.CustomerEmail,
                RecipientPhone = evt.CustomerPhone,
                CustomerName   = evt.CustomerName,
                Type           = NotificationType.Sms,
                Message        = $"FAILED: {ex.Message}",
                Status         = NotificationStatus.Failed,
                SentAt         = DateTime.UtcNow
            }, ct);

            await db.SaveChangesAsync(ct);
        }
    }
}
