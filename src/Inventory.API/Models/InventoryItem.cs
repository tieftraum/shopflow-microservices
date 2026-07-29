namespace Inventory.API.Models;

/// <summary>
/// Represents stock levels for a product.
/// Lives ONLY in Inventory.API's own private SQLite database.
/// </summary>
public class InventoryItem
{
    public string ProductId { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public int Stock { get; set; }
    public DateTime LastUpdated { get; set; } = DateTime.UtcNow;
}
