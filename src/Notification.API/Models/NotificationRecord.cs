using Notification.API.Models.Enums;

namespace Notification.API.Models;

/// <summary>
/// Records each notification sent (or attempted).
/// Stored in Notification.API's own private SQLite database.
/// </summary>
public class NotificationRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid OrderId { get; set; }
    public string RecipientEmail { get; set; } = string.Empty;
    public string RecipientPhone { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public NotificationType Type { get; set; }
    public string Message { get; set; } = string.Empty;
    public NotificationStatus Status { get; set; }
    public DateTime SentAt { get; set; } = DateTime.UtcNow;
}
