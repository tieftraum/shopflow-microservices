using Inventory.API.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Inventory.API.Controllers;

[ApiController]
[Route("inventory")]
public class InventoryController(InventoryDbContext db) : ControllerBase
{
    // GET /inventory — List all products with current stock
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
    {
        var items = await db.InventoryItems
            .OrderBy(i => i.ProductName)
            .ToListAsync(ct);
        return Ok(items);
    }

    // GET /inventory/{productId} — Check stock for a specific product
    [HttpGet("{productId}")]
    public async Task<IActionResult> GetByProductId(string productId, CancellationToken ct)
    {
        var item = await db.InventoryItems.FindAsync([productId], ct);
        if (item is null)
            return NotFound($"Product '{productId}' not found in inventory.");
        return Ok(item);
    }
}
