using MaintenanceWebApi.Data;
using MaintenanceWebApi.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace MaintenanceWebApi.Controllers;

[Authorize(Roles = "Admin,SuperAdmin")]
[Route("{tenantSlug}/admin/inventory/items")]
public class AdminInventoryItemsController : Controller
{
    private readonly ApplicationDbContext _db;

    public AdminInventoryItemsController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string tenantSlug)
    {
        ViewData["tenantSlug"] = tenantSlug;

        var items = await _db.InventoryItems
            .OrderBy(x => x.Name)
            .ToListAsync();

        return View(items);
    }

    [HttpGet("new")]
    public IActionResult New(string tenantSlug)
    {
        ViewData["tenantSlug"] = tenantSlug;
        return View();
    }

    [HttpPost("new")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> New(string tenantSlug, InventoryItem input)
    {
        ViewData["tenantSlug"] = tenantSlug;

        if (!ModelState.IsValid) return View(input);

        // IMPORTANT: TenantId is set from DbContext filter context (see notes below)
        // but we still explicitly set it to be safe.
        input.TenantId = _db.TenantId;

        input.IsActive = true;
        input.CreatedAt = DateTime.UtcNow;

        _db.InventoryItems.Add(input);
        await _db.SaveChangesAsync();

        TempData["Ok"] = "Item created.";
        return RedirectToAction(nameof(Index), new { tenantSlug });
    }

    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(string tenantSlug, int id)
    {
        ViewData["tenantSlug"] = tenantSlug;

        var item = await _db.InventoryItems.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return NotFound();

        return View(item);
    }

    [HttpPost("{id:int}/edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string tenantSlug, int id, InventoryItem input)
    {
        ViewData["tenantSlug"] = tenantSlug;

        var item = await _db.InventoryItems.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return NotFound();

        if (!ModelState.IsValid) return View(item);

        item.Name = input.Name;
        item.Sku = input.Sku;
        item.Unit = input.Unit;
        item.Category = input.Category;
        item.ReorderLevel = input.ReorderLevel;
        item.IsActive = input.IsActive;

        await _db.SaveChangesAsync();

        TempData["Ok"] = "Item updated.";
        return RedirectToAction(nameof(Index), new { tenantSlug });
    }

    [HttpPost("{id:int}/deactivate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(string tenantSlug, int id)
    {
        var item = await _db.InventoryItems.FirstOrDefaultAsync(x => x.Id == id);
        if (item == null) return NotFound();

        item.IsActive = false;
        await _db.SaveChangesAsync();

        TempData["Ok"] = "Item deactivated.";
        return RedirectToAction(nameof(Index), new { tenantSlug });
    }
}
