using MaintenanceWebApi.Data;
using MaintenanceWebApi.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace MaintenanceWebApi.Controllers;

[Authorize]
[Route("{tenantSlug}/admin/inventory/stock")]
public class AdminInventoryStockController : Controller
{
    private readonly ApplicationDbContext _db;

    public AdminInventoryStockController(ApplicationDbContext db)
    {
        _db = db;
    }

    /// GET: /{tenantSlug}/admin/inventory/stock
[HttpGet("")]
public async Task<IActionResult> Index(string tenantSlug, int? locationId = null, string? q = null)
{
    // dropdown data for filters
    ViewBag.Locations = await _db.InventoryLocations
        .Where(x => x.IsActive)
        .OrderBy(x => x.Name)
        .ToListAsync();

    ViewBag.LocationId = locationId;
    ViewBag.Q = q ?? "";

    var query = _db.InventoryStocks
        .Include(x => x.InventoryItem)
        .Include(x => x.InventoryLocation)
        .AsQueryable();

    if (locationId.HasValue)
        query = query.Where(x => x.InventoryLocationId == locationId.Value);

    if (!string.IsNullOrWhiteSpace(q))
    {
        var term = q.Trim();
        query = query.Where(x =>
            x.InventoryItem != null &&
            (x.InventoryItem.Name.Contains(term) ||
             (x.InventoryItem.Sku != null && x.InventoryItem.Sku.Contains(term))));
    }

    var rows = await query
        .OrderBy(x => x.InventoryLocation!.Name)
        .ThenBy(x => x.InventoryItem!.Name)
        .ToListAsync();

    return View(rows); // ✅ never null
}


    // ✅ GET: /{tenantSlug}/admin/inventory/stock/new
    [HttpGet("new")]
    public async Task<IActionResult> New(string tenantSlug)
    {
        ViewBag.Locations = await _db.InventoryLocations
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .ToListAsync();

        ViewBag.Items = await _db.InventoryItems
            .Where(x => x.IsActive)
            .OrderBy(x => x.Name)
            .ToListAsync();

        return View();
    }

    // ✅ POST: /{tenantSlug}/admin/inventory/stock/new
    [HttpPost("new")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> New(
        string tenantSlug,
        int inventoryLocationId,
        int inventoryItemId,
        decimal quantity,
        decimal? unitCost,
        string? reference,
        string? note)
    {
        if (inventoryLocationId <= 0 || inventoryItemId <= 0)
        {
            TempData["Err"] = "Please select a location and item.";
            return RedirectToAction(nameof(New), new { tenantSlug });
        }

        if (quantity <= 0)
        {
            TempData["Err"] = "Quantity must be greater than 0.";
            return RedirectToAction(nameof(New), new { tenantSlug });
        }

        // Ensure stock row exists (upsert)
        var stock = await _db.InventoryStocks
            .FirstOrDefaultAsync(x =>
                x.InventoryLocationId == inventoryLocationId &&
                x.InventoryItemId == inventoryItemId);

        if (stock == null)
        {
            stock = new InventoryStock
            {
                TenantId = _db.TenantId,
                InventoryLocationId = inventoryLocationId,
                InventoryItemId = inventoryItemId,
                QuantityOnHand = 0,
                UpdatedAt = DateTime.UtcNow
            };
            _db.InventoryStocks.Add(stock);
        }

        stock.QuantityOnHand += quantity;
        stock.UpdatedAt = DateTime.UtcNow;

        // Optional but recommended: create a movement entry so audit trail stays complete
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("userId");
        int.TryParse(userIdStr, out var actorUserId);

        _db.InventoryMovements.Add(new InventoryMovement
        {
            TenantId = _db.TenantId,
            InventoryItemId = inventoryItemId,
            FromLocationId = null,
            ToLocationId = inventoryLocationId,
            Type = InventoryMovementType.Purchase, // or Adjustment
            Quantity = quantity,
            UnitCost = unitCost,
            Reference = string.IsNullOrWhiteSpace(reference) ? null : reference,
            Note = string.IsNullOrWhiteSpace(note) ? "Stock added" : note,
            CreatedByUserId = actorUserId,
            CreatedAt = DateTime.UtcNow
        });

        await _db.SaveChangesAsync();

        TempData["Ok"] = "Stock added successfully.";
        return RedirectToAction(nameof(Index), new { tenantSlug });
    }
}
