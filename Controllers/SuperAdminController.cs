using MaintenanceWebApi.Data;
using MaintenanceWebApi.Models.Entities;
using MaintenanceWebApi.ViewModels.SuperAdmin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MaintenanceWebApi.Controllers
{
    [Authorize(Roles = "SuperAdmin")]
    [Route("sa")]
    public class SuperAdminController : Controller
    {
        private readonly ApplicationDbContext _db;

        public SuperAdminController(ApplicationDbContext db)
        {
            _db = db;
        }

        [HttpGet("tenants")]
        public async Task<IActionResult> Tenants()
        {
            var tenants = await _db.Tenants
                .IgnoreQueryFilters()
                .AsNoTracking()
                .OrderByDescending(t => t.IsActive)
                .ThenBy(t => t.Name)
                .ToListAsync();

            return View(tenants);
        }

        [HttpGet("tenants/{id:int}/edit")]
        public async Task<IActionResult> EditTenant(int id)
        {
            var t = await _db.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id);
            if (t == null) return NotFound();

            var vm = new TenantEditVm
            {
                Id = t.Id,
                Name = t.Name,
                Slug = t.Slug,
                IsActive = t.IsActive
            };

            return View(vm);
        }

        [ValidateAntiForgeryToken]
        [HttpPost("tenants/{id:int}/edit")]
        public async Task<IActionResult> EditTenant(int id, TenantEditVm vm)
        {
            if (id != vm.Id) return BadRequest();

            if (string.IsNullOrWhiteSpace(vm.Name))
                ModelState.AddModelError(nameof(vm.Name), "Name is required.");

            if (string.IsNullOrWhiteSpace(vm.Slug))
                ModelState.AddModelError(nameof(vm.Slug), "Slug is required.");

            if (!ModelState.IsValid) return View(vm);

            var t = await _db.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id);
            if (t == null) return NotFound();

            vm.Slug = vm.Slug.Trim().ToLowerInvariant();

            var slugExists = await _db.Tenants.IgnoreQueryFilters()
                .AnyAsync(x => x.Id != id && x.Slug == vm.Slug);

            if (slugExists)
            {
                ModelState.AddModelError(nameof(vm.Slug), "Slug already exists.");
                return View(vm);
            }

            t.Name = vm.Name.Trim();
            t.Slug = vm.Slug;
            t.IsActive = vm.IsActive;

            await _db.SaveChangesAsync();
            TempData["Ok"] = "Tenant updated.";
            return Redirect("/sa/tenants");
        }

        [ValidateAntiForgeryToken]
        [HttpPost("tenants/{id:int}/toggle")]
        public async Task<IActionResult> ToggleTenant(int id)
        {
            var t = await _db.Tenants.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id);
            if (t == null) return NotFound();

            t.IsActive = !t.IsActive;
            await _db.SaveChangesAsync();

            TempData["Ok"] = $"Tenant {(t.IsActive ? "activated" : "deactivated")}.";
            return Redirect("/sa/tenants");
        }


        [HttpGet("users")]
        public async Task<IActionResult> Users(string? q = null)
        {
            var query = _db.Users
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Include(u => u.Tenant)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                query = query.Where(u =>
                    u.Email.Contains(q) ||
                    u.FullName.Contains(q));
            }

            var users = await query
                .OrderBy(u => u.TenantId)
                .ThenBy(u => u.FullName)
                .ToListAsync();

            ViewBag.Q = q;
            return View(users);
        }

        [HttpGet("users/{id:int}/edit")]
        public async Task<IActionResult> EditUser(int id)
        {
            var u = await _db.Users.IgnoreQueryFilters().Include(x => x.Tenant).FirstOrDefaultAsync(x => x.Id == id);
            if (u == null) return NotFound();

            var tenants = await _db.Tenants.IgnoreQueryFilters().AsNoTracking()
                .OrderByDescending(t => t.IsActive).ThenBy(t => t.Name).ToListAsync();

            var vm = new UserEditVm
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email,
                Role = u.Role,
                TenantId = u.TenantId,
                IsActive = u.IsActive,
                TenantOptions = tenants.Select(t => new TenantOptionVm { Id = t.Id, Name = t.Name, Slug = t.Slug, IsActive = t.IsActive }).ToList(),
                RoleOptions = new List<string> { UserRole.User, UserRole.Staff, UserRole.Admin, UserRole.SuperAdmin }
            };

            return View(vm);
        }

        [ValidateAntiForgeryToken]
        [HttpPost("users/{id:int}/edit")]
        public async Task<IActionResult> EditUser(int id, UserEditVm vm)
        {
            if (id != vm.Id) return BadRequest();

            if (string.IsNullOrWhiteSpace(vm.FullName))
                ModelState.AddModelError(nameof(vm.FullName), "Full name is required.");

            if (string.IsNullOrWhiteSpace(vm.Email))
                ModelState.AddModelError(nameof(vm.Email), "Email is required.");

            if (string.IsNullOrWhiteSpace(vm.Role))
                ModelState.AddModelError(nameof(vm.Role), "Role is required.");

            if (!ModelState.IsValid)
            {
                // repopulate dropdowns
                vm = await RepopulateUserEditOptions(vm);
                return View(vm);
            }

            var u = await _db.Users.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id);
            if (u == null) return NotFound();

            var email = vm.Email.Trim().ToLowerInvariant();
            var emailExists = await _db.Users.IgnoreQueryFilters()
                .AnyAsync(x => x.Id != id && x.Email.ToLower() == email);

            if (emailExists)
            {
                ModelState.AddModelError(nameof(vm.Email), "Email already exists.");
                vm = await RepopulateUserEditOptions(vm);
                return View(vm);
            }

            var tenantExists = await _db.Tenants.IgnoreQueryFilters().AnyAsync(t => t.Id == vm.TenantId);
            if (!tenantExists)
            {
                ModelState.AddModelError(nameof(vm.TenantId), "Tenant not found.");
                vm = await RepopulateUserEditOptions(vm);
                return View(vm);
            }

            u.FullName = vm.FullName.Trim();
            u.Email = email;
            u.Role = vm.Role.Trim();
            u.TenantId = vm.TenantId;
            u.IsActive = vm.IsActive;
            u.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            TempData["Ok"] = "User updated.";
            return Redirect("/sa/users");
        }

        [ValidateAntiForgeryToken]
        [HttpPost("users/{id:int}/toggle")]
        public async Task<IActionResult> ToggleUser(int id)
        {
            var u = await _db.Users.IgnoreQueryFilters().FirstOrDefaultAsync(x => x.Id == id);
            if (u == null) return NotFound();

            // Safety: don't allow superadmin to deactivate themselves accidentally
            var meIdStr = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (int.TryParse(meIdStr, out var meId) && meId == u.Id)
            {
                TempData["Err"] = "You cannot deactivate your own account.";
                return Redirect("/sa/users");
            }

            u.IsActive = !u.IsActive;
            u.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();
            TempData["Ok"] = $"User {(u.IsActive ? "activated" : "deactivated")}.";
            return Redirect("/sa/users");
        }

        private async Task<UserEditVm> RepopulateUserEditOptions(UserEditVm vm)
        {
            var tenants = await _db.Tenants.IgnoreQueryFilters().AsNoTracking()
                .OrderByDescending(t => t.IsActive).ThenBy(t => t.Name).ToListAsync();

            vm.TenantOptions = tenants.Select(t => new TenantOptionVm { Id = t.Id, Name = t.Name, Slug = t.Slug, IsActive = t.IsActive }).ToList();
            vm.RoleOptions = new List<string> { UserRole.User, UserRole.Staff, UserRole.Admin, UserRole.SuperAdmin };
            return vm;
        }

        [HttpGet("requests")]
        public async Task<IActionResult> Requests(string? status = null, string? q = null)
        {
            var query = _db.MaintenanceRequests
                .IgnoreQueryFilters()
                .AsNoTracking()
                .Include(r => r.User)
                .Include(r => r.Tenant)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
                query = query.Where(r => r.Status == status);

            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                query = query.Where(r =>
                    r.Title.Contains(q) ||
                    r.Description.Contains(q) ||
                    (r.User != null && (r.User.Email.Contains(q) || r.User.FullName.Contains(q))));
            }

            var requests = await query
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            ViewBag.Status = status;
            ViewBag.Q = q;
            return View(requests);
        }
    }
}