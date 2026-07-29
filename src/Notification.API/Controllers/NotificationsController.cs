using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Notification.API.Data;

namespace Notification.API.Controllers;

[ApiController]
[Route("notifications")]
public class NotificationsController(NotificationDbContext db) : ControllerBase
{
    // GET /notifications — View all notifications sent by this service
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var records = await db.Notifications
            .AsNoTracking()
            .OrderByDescending(n => n.SentAt)
            .ToListAsync(ct);
        return Ok(records);
    }

    // GET /notifications/order/{orderId} — View notifications for a specific order
    [HttpGet("order/{orderId:guid}")]
    public async Task<IActionResult> GetByOrderId(Guid orderId, CancellationToken ct)
    {
        var records = await db.Notifications
            .AsNoTracking()
            .Where(n => n.OrderId == orderId)
            .OrderByDescending(n => n.SentAt)
            .ToListAsync(ct);

        if (records.Count == 0)
            return NotFound($"No notifications found for Order {orderId}.");

        return Ok(records);
    }
}
