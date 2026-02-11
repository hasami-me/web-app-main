using MaintenanceWebApi.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MaintenanceWebApi.Controllers;

[Authorize(Roles = "Admin,SuperAdmin")]
[Route("{tenantSlug}/admin/inventory/stock")]
public class AdminInventoryStockController : Controller
{
    private readonly ApplicationDbContext _db;

    public AdminInventoryStockController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string tenantSlug, int? locationId, string? q)
    {
        ViewData["tenantSlug"] = tenantSlug;

        var locations = await _db.InventoryLocations
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .ToListAsync();

        var query = _db.InventoryStocks
            .Include(x => x.InventoryItem)
            .Include(x => x.InventoryLocation)
            .AsQueryable();

        if (locationId.HasValue)
            query = query.Where(x => x.InventoryLocationId == locationId.Value);

        if (!string.IsNullOrWhiteSpace(q))
            query = query.Where(x => x.InventoryItem.Name.ToLower().Contains(q.ToLower()) ||
                                     (x.InventoryItem.Sku != null && x.InventoryItem.Sku.ToLower().Contains(q.ToLower())));

        var rows = await query
            .OrderBy(x => x.InventoryLocation.Name)
            .ThenBy(x => x.InventoryItem.Name)
            .ToListAsync();

        ViewBag.Locations = locations;
        ViewBag.LocationId = locationId;
        ViewBag.Q = q;

        return View(rows);
    }
}
