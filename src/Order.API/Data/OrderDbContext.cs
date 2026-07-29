using Microsoft.EntityFrameworkCore;
using Order.API.Models;

namespace Order.API.Data;

/// <summary>
/// Order service's own database context.
/// KEY PRINCIPLE: This database is PRIVATE to Order.API.
/// No other service connects to this DB. Data is shared only via events.
/// </summary>
public class OrderDbContext(DbContextOptions<OrderDbContext> options) : DbContext(options)
{
    public DbSet<Models.Order> Orders => Set<Models.Order>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Models.Order>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.TotalAmount).HasColumnType("decimal(18,2)");
            entity.Property(e => e.Status).HasConversion<string>();
        });
    }
}
