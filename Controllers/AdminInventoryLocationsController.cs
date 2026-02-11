using MaintenanceWebApi.Data;
using MaintenanceWebApi.Models.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MaintenanceWebApi.Controllers;

[Authorize(Roles = "Admin,SuperAdmin")]
[Route("{tenantSlug}/admin/inventory/locations")]
public class AdminInventoryLocationsController : Controller
{
    private readonly ApplicationDbContext _db;

    public AdminInventoryLocationsController(ApplicationDbContext db)
    {
        _db = db;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string tenantSlug)
    {
        ViewData["tenantSlug"] = tenantSlug;

        var locations = await _db.InventoryLocations
            .OrderBy(x => x.Name)
            .ToListAsync();

        return View(locations);
    }

    [HttpGet("new")]
    public IActionResult New(string tenantSlug)
    {
        ViewData["tenantSlug"] = tenantSlug;
        return View();
    }

    [HttpPost("new")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> New(string tenantSlug, InventoryLocation input)
    {
        ViewData["tenantSlug"] = tenantSlug;

        if (!ModelState.IsValid) return View(input);

        input.TenantId = _db.TenantId;
        input.IsActive = true;
        input.CreatedAt = DateTime.UtcNow;

        _db.InventoryLocations.Add(input);
        await _db.SaveChangesAsync();

        TempData["Ok"] = "Location created.";
        return RedirectToAction(nameof(Index), new { tenantSlug });
    }

    [HttpGet("{id:int}/edit")]
    public async Task<IActionResult> Edit(string tenantSlug, int id)
    {
        ViewData["tenantSlug"] = tenantSlug;

        var loc = await _db.InventoryLocations.FirstOrDefaultAsync(x => x.Id == id);
        if (loc == null) return NotFound();

        return View(loc);
    }

    [HttpPost("{id:int}/edit")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string tenantSlug, int id, InventoryLocation input)
    {
        ViewData["tenantSlug"] = tenantSlug;

        var loc = await _db.InventoryLocations.FirstOrDefaultAsync(x => x.Id == id);
        if (loc == null) return NotFound();

        if (!ModelState.IsValid) return View(loc);

        loc.Name = input.Name;
        loc.Code = input.Code;
        loc.Address = input.Address;
        loc.IsActive = input.IsActive;

        await _db.SaveChangesAsync();

        TempData["Ok"] = "Location updated.";
        return RedirectToAction(nameof(Index), new { tenantSlug });
    }

    [HttpPost("{id:int}/deactivate")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Deactivate(string tenantSlug, int id)
    {
        var loc = await _db.InventoryLocations.FirstOrDefaultAsync(x => x.Id == id);
        if (loc == null) return NotFound();

        loc.IsActive = false;
        await _db.SaveChangesAsync();

        TempData["Ok"] = "Location deactivated.";
        return RedirectToAction(nameof(Index), new { tenantSlug });
    }
}
