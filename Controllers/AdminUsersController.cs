using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MaintenanceWebApi.Data;
using MaintenanceWebApi.Models.Entities;
using MaintenanceWebApi.ViewModels.Admin;
using System.Reflection;

namespace MaintenanceWebApi.Controllers
{
    [Authorize]
    [Route("{tenantSlug}/admin/users")]
    public class AdminUsersController : Controller
    {
        private readonly ApplicationDbContext _db;

        public AdminUsersController(ApplicationDbContext db)
        {
            _db = db;
        }

        private bool IsAdmin() => User.IsInRole("Admin");

        private static List<string> GetRoleOptions()
        {
            return typeof(UserRole)
                .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
                .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
                .Select(f => (string)f.GetRawConstantValue()!)
                .Distinct()
                .OrderBy(x => x)
                .ToList();
        }

        // GET: /{tenantSlug}/admin/users
        [HttpGet("")]
        public async Task<IActionResult> Index(string tenantSlug, string? q = null, string? role = null)
        {
            if (!IsAdmin()) return Forbid();

            var query = _db.Users.AsNoTracking().OrderBy(u => u.FullName).AsQueryable();

            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                query = query.Where(u => u.FullName.Contains(q) || u.Email.Contains(q));
            }

            if (!string.IsNullOrWhiteSpace(role))
                query = query.Where(u => u.Role == role);

            var users = await query
                .Select(u => new AdminUserRowVm
                {
                    Id = u.Id,
                    FullName = u.FullName,
                    Email = u.Email,
                    Role = u.Role,
                    IsActive = u.IsActive,
                    CreatedAt = u.CreatedAt
                })
                .ToListAsync();

            var vm = new AdminUsersIndexVm
            {
                Q = q,
                Role = role,
                RoleOptions = GetRoleOptions(),
                Users = users
            };

            ViewData["tenantSlug"] = tenantSlug;
            return View("~/Views/AdminUsers/Users.cshtml", vm);
        }

        // POST: /{tenantSlug}/admin/users/{id}/role
        [ValidateAntiForgeryToken]
        [HttpPost("{id:int}/role")]
        public async Task<IActionResult> UpdateRole(string tenantSlug, int id, [FromForm] UpdateUserRoleVm vm)
        {
            if (!IsAdmin()) return Forbid();

            var roles = GetRoleOptions();
            if (!roles.Contains(vm.Role))
            {
                TempData["Err"] = "Invalid role selected.";
                return Redirect($"/{tenantSlug}/admin/users");
            }

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (user == null) return NotFound();

            user.Role = vm.Role;
            user.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            TempData["Ok"] = $"Updated role for {user.Email}.";
            return Redirect($"/{tenantSlug}/admin/users");
        }

        // POST: /{tenantSlug}/admin/users/{id}/toggle
        [ValidateAntiForgeryToken]
        [HttpPost("{id:int}/toggle")]
        public async Task<IActionResult> ToggleActive(string tenantSlug, int id)
        {
            if (!IsAdmin()) return Forbid();

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (user == null) return NotFound();

            user.IsActive = !user.IsActive;
            user.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            TempData["Ok"] = user.IsActive ? "User activated." : "User deactivated.";
            return Redirect($"/{tenantSlug}/admin/users");
        }

        // GET: /{tenantSlug}/admin/users/new
        [HttpGet("new")]
        public IActionResult New(string tenantSlug)
        {
            if (!IsAdmin()) return Forbid();

            var roleOptions = GetRoleOptions();

            var vm = new CreateUserVm
            {
                RoleOptions = roleOptions,
                Role = roleOptions.Contains("User") ? "User" : (roleOptions.FirstOrDefault() ?? "User"),
                IsActive = true
            };

            ViewData["tenantSlug"] = tenantSlug;
            return View("~/Views/AdminUsers/New.cshtml", vm);
        }

        // POST: /{tenantSlug}/admin/users/new
        [ValidateAntiForgeryToken]
        [HttpPost("new")]
        public async Task<IActionResult> New(string tenantSlug, [FromForm] CreateUserVm vm)
        {
            if (!IsAdmin()) return Forbid();

            vm.RoleOptions = GetRoleOptions();

            if (!vm.RoleOptions.Contains(vm.Role))
                ModelState.AddModelError(nameof(vm.Role), "Invalid role selected.");

            if (!ModelState.IsValid)
            {
                ViewData["tenantSlug"] = tenantSlug;
                return View("~/Views/AdminUsers/New.cshtml", vm);
            }

            var email = vm.Email.Trim().ToLowerInvariant();

            var exists = await _db.Users.AnyAsync(u => u.Email.ToLower() == email);
            if (exists)
            {
                ModelState.AddModelError(nameof(vm.Email), "Email already exists.");
                ViewData["tenantSlug"] = tenantSlug;
                return View("~/Views/AdminUsers/New.cshtml", vm);
            }

            var user = new User
            {
                FullName = vm.FullName.Trim(),
                Email = email,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(vm.Password),
                Role = vm.Role,
                IsActive = vm.IsActive,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            _db.Users.Add(user);
            await _db.SaveChangesAsync();

            TempData["Ok"] = $"User created: {user.Email}";
            return Redirect($"/{tenantSlug}/admin/users");
        }

        // GET: /{tenantSlug}/admin/users/{id}/edit
        [HttpGet("{id:int}/edit")]
        public async Task<IActionResult> Edit(string tenantSlug, int id)
        {
            if (!IsAdmin()) return Forbid();

            var user = await _db.Users.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id);
            if (user == null) return NotFound();

            var vm = new EditUserVm
            {
                Id = user.Id,
                FullName = user.FullName,
                Email = user.Email,
                Role = user.Role,
                IsActive = user.IsActive,
                RoleOptions = GetRoleOptions()
            };

            ViewData["tenantSlug"] = tenantSlug;
            return View("~/Views/AdminUsers/Edit.cshtml", vm);
        }

        // POST: /{tenantSlug}/admin/users/{id}/edit
        [ValidateAntiForgeryToken]
        [HttpPost("{id:int}/edit")]
        public async Task<IActionResult> Edit(string tenantSlug, int id, [FromForm] EditUserVm vm)
        {
            if (!IsAdmin()) return Forbid();

            vm.RoleOptions = GetRoleOptions();

            if (id != vm.Id) return BadRequest();

            if (!vm.RoleOptions.Contains(vm.Role))
                ModelState.AddModelError(nameof(vm.Role), "Invalid role selected.");

            if (!ModelState.IsValid)
            {
                ViewData["tenantSlug"] = tenantSlug;
                return View("~/Views/AdminUsers/Edit.cshtml", vm);
            }

            var user = await _db.Users.FirstOrDefaultAsync(u => u.Id == id);
            if (user == null) return NotFound();

            var email = vm.Email.Trim().ToLowerInvariant();

            var emailTaken = await _db.Users.AnyAsync(u => u.Id != id && u.Email.ToLower() == email);
            if (emailTaken)
            {
                ModelState.AddModelError(nameof(vm.Email), "Email already exists.");
                ViewData["tenantSlug"] = tenantSlug;
                return View("~/Views/AdminUsers/Edit.cshtml", vm);
            }

            user.FullName = vm.FullName.Trim();
            user.Email = email;
            user.Role = vm.Role;
            user.IsActive = vm.IsActive;

            if (!string.IsNullOrWhiteSpace(vm.NewPassword))
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(vm.NewPassword);

            user.UpdatedAt = DateTime.UtcNow;

            await _db.SaveChangesAsync();

            TempData["Ok"] = $"User updated: {user.Email}";
            return Redirect($"/{tenantSlug}/admin/users");
        }
    }
}
