using MaintenanceWebApi.Data;
using MaintenanceWebApi.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace MaintenanceWebApi.Controllers;

[Authorize(Roles = "Admin,SuperAdmin")]
[Route("{tenantSlug}/admin/inventory/movements")]
public class AdminInventoryMovementsController : Controller
{
    private readonly ApplicationDbContext _db;

    public AdminInventoryMovementsController(ApplicationDbContext db)
    {
        _db = db;
    }

    private static int GetUserId(ClaimsPrincipal user)
    {
        var userIdStr = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("userId");
        if (!int.TryParse(userIdStr, out var userId)) throw new UnauthorizedAccessException("Invalid user id claim.");
        return userId;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string tenantSlug)
    {
        ViewData["tenantSlug"] = tenantSlug;

        var movements = await _db.InventoryMovements
            .Include(x => x.InventoryItem)
            .Include(x => x.FromLocation)
            .Include(x => x.ToLocation)
            .OrderByDescending(x => x.CreatedAt)
            .Take(200)
            .ToListAsync();

        return View(movements);
    }

    [HttpGet("new")]
    public async Task<IActionResult> New(string tenantSlug)
    {
        ViewData["tenantSlug"] = tenantSlug;

        ViewBag.Items = await _db.InventoryItems.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        ViewBag.Locations = await _db.InventoryLocations.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();

        return View();
    }

    [HttpPost("new")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> New(string tenantSlug, InventoryMovement input)
    {
        ViewData["tenantSlug"] = tenantSlug;

        // Reload dropdowns on validation fail
        ViewBag.Items = await _db.InventoryItems.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();
        ViewBag.Locations = await _db.InventoryLocations.Where(x => x.IsActive).OrderBy(x => x.Name).ToListAsync();

        if (input.Quantity <= 0)
            ModelState.AddModelError(nameof(input.Quantity), "Quantity must be greater than 0.");

        // Validate based on movement type
        switch (input.Type)
        {
            case InventoryMovementType.Purchase:
                if (input.ToLocationId == null) ModelState.AddModelError(nameof(input.ToLocationId), "To Location is required.");
                input.FromLocationId = null;
                break;

            case InventoryMovementType.Issue:
                if (input.FromLocationId == null) ModelState.AddModelError(nameof(input.FromLocationId), "From Location is required.");
                input.ToLocationId = null;
                break;

            case InventoryMovementType.Transfer:
                if (input.FromLocationId == null) ModelState.AddModelError(nameof(input.FromLocationId), "From Location is required.");
                if (input.ToLocationId == null) ModelState.AddModelError(nameof(input.ToLocationId), "To Location is required.");
                if (input.FromLocationId != null && input.ToLocationId != null && input.FromLocationId == input.ToLocationId)
                    ModelState.AddModelError("", "From and To location cannot be the same.");
                break;

            case InventoryMovementType.Adjustment:
                if (input.ToLocationId == null && input.FromLocationId == null)
                    ModelState.AddModelError("", "Select a location for adjustment.");
                // We treat adjustment as affecting ToLocation if supplied; otherwise FromLocation
                break;
        }

        if (!ModelState.IsValid) return View(input);

        // Ensure item exists (tenant filtered)
        var item = await _db.InventoryItems.FirstOrDefaultAsync(x => x.Id == input.InventoryItemId && x.IsActive);
        if (item == null) return NotFound("Item not found.");

        // Apply stock updates inside a transaction
        await using var tx = await _db.Database.BeginTransactionAsync();

        // helper local function
        async Task<InventoryStock> GetStockRowAsync(int itemId, int locationId)
        {
            var row = await _db.InventoryStocks
                .FirstOrDefaultAsync(x => x.InventoryItemId == itemId && x.InventoryLocationId == locationId);

            if (row == null)
            {
                row = new InventoryStock
                {
                    TenantId = _db.TenantId,
                    InventoryItemId = itemId,
                    InventoryLocationId = locationId,
                    QuantityOnHand = 0m
                };
                _db.InventoryStocks.Add(row);
                await _db.SaveChangesAsync();
            }
            return row;
        }

        // Update stock
        if (input.Type == InventoryMovementType.Purchase && input.ToLocationId != null)
        {
            var toStock = await GetStockRowAsync(input.InventoryItemId, input.ToLocationId.Value);
            toStock.QuantityOnHand += input.Quantity;
        }
        else if (input.Type == InventoryMovementType.Issue && input.FromLocationId != null)
        {
            var fromStock = await GetStockRowAsync(input.InventoryItemId, input.FromLocationId.Value);
            if (fromStock.QuantityOnHand < input.Quantity)
            {
                await tx.RollbackAsync();
                ModelState.AddModelError("", $"Insufficient stock. Available: {fromStock.QuantityOnHand} {item.Unit}");
                return View(input);
            }
            fromStock.QuantityOnHand -= input.Quantity;
        }
        else if (input.Type == InventoryMovementType.Transfer && input.FromLocationId != null && input.ToLocationId != null)
        {
            var fromStock = await GetStockRowAsync(input.InventoryItemId, input.FromLocationId.Value);
            if (fromStock.QuantityOnHand < input.Quantity)
            {
                await tx.RollbackAsync();
                ModelState.AddModelError("", $"Insufficient stock. Available: {fromStock.QuantityOnHand} {item.Unit}");
                return View(input);
            }
            var toStock = await GetStockRowAsync(input.InventoryItemId, input.ToLocationId.Value);

            fromStock.QuantityOnHand -= input.Quantity;
            toStock.QuantityOnHand += input.Quantity;
        }
        else if (input.Type == InventoryMovementType.Adjustment)
        {
            var locId = input.ToLocationId ?? input.FromLocationId!.Value;
            var stock = await GetStockRowAsync(input.InventoryItemId, locId);
            stock.QuantityOnHand += input.Quantity; // For MVP: adjustment is +/- entered by admin
            input.FromLocationId = null;
            input.ToLocationId = locId;
        }

        // Save movement
        input.TenantId = _db.TenantId;
        input.CreatedByUserId = GetUserId(User);
        input.CreatedAt = DateTime.UtcNow;

        _db.InventoryMovements.Add(input);

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        TempData["Ok"] = "Movement recorded and stock updated.";
        return RedirectToAction(nameof(Index), new { tenantSlug });
    }
}
