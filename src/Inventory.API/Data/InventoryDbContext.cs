using Inventory.API.Models;
using Microsoft.EntityFrameworkCore;

namespace Inventory.API.Data;

/// <summary>
/// Inventory service's own database context.
/// KEY PRINCIPLE: This database is PRIVATE to Inventory.API.
/// Only this service reads/writes here. No shared tables with Order.API.
/// </summary>
public class InventoryDbContext(DbContextOptions<InventoryDbContext> options) : DbContext(options)
{
    public DbSet<InventoryItem> InventoryItems => Set<InventoryItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<InventoryItem>(entity =>
        {
            entity.HasKey(e => e.ProductId);
        });

        // Seed some initial inventory data so you can see stock being decremented
        modelBuilder.Entity<InventoryItem>().HasData(
            new InventoryItem { ProductId = "PROD-001", ProductName = "Laptop Pro 15",     Stock = 50,  LastUpdated = DateTime.UtcNow },
            new InventoryItem { ProductId = "PROD-002", ProductName = "Wireless Headphones", Stock = 200, LastUpdated = DateTime.UtcNow },
            new InventoryItem { ProductId = "PROD-003", ProductName = "USB-C Hub",           Stock = 150, LastUpdated = DateTime.UtcNow },
            new InventoryItem { ProductId = "PROD-004", ProductName = "Mechanical Keyboard", Stock = 75,  LastUpdated = DateTime.UtcNow }
        );
    }
}
