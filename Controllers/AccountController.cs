using MaintenanceWebApi.Data;
using MaintenanceWebApi.Models;
using MaintenanceWebApi.Models.Entities;
using MaintenanceWebApi.ViewModels.Account;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace MaintenanceWebApi.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _db;

        public AccountController(ApplicationDbContext db)
        {
            _db = db;
        }

        [HttpGet("/account/login")]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View(new LoginVm());
        }

        [ValidateAntiForgeryToken]
        [HttpPost("/account/login")]
        public async Task<IActionResult> Login(LoginVm vm, string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;

            if (!ModelState.IsValid)
                return View(vm);

            var email = vm.Email.Trim().ToLowerInvariant();

            var user = await _db.Users
                 .IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.Email.ToLower() == email && u.IsActive);

            //if (user == null || string.IsNullOrWhiteSpace(user.PasswordHash) ||
            //    !BCrypt.Net.BCrypt.Verify(vm.Password, user.PasswordHash))
            //{
            //    ModelState.AddModelError("", "Invalid email or password.");
            //    return View(vm);
            //}
            if (user == null)
                throw new Exception("Login: user query returned NULL");

            if (string.IsNullOrWhiteSpace(user.Email))
                throw new Exception($"Login: user.Email is NULL/empty for userId={user.Id}");

            if (user.FullName == null && user.Email == null)
                throw new Exception($"Login: both FullName and Email are NULL for userId={user.Id}");
            // Build claims

            // load tenant for redirect (even if superadmin has a tenantId)
            var tenant = await _db.Tenants
                .IgnoreQueryFilters()
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == user.TenantId && t.IsActive);

            if (tenant == null && user.Role != UserRole.SuperAdmin)
            {
                ModelState.AddModelError("", "Tenant not found for this user.");
                return View(vm);
            }


            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.FullName ?? user.Email),
                new Claim(ClaimTypes.Email, user.Email),
                new Claim(ClaimTypes.Role, user.Role.ToString()),
                new Claim("TenantId", user.TenantId.ToString()),
                new Claim("TenantSlug", tenant?.Slug ?? "")
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            var principal = new ClaimsPrincipal(identity);

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                principal,
                new AuthenticationProperties
                {
                    IsPersistent = vm.RememberMe,
                    ExpiresUtc = DateTimeOffset.UtcNow.AddHours(24)
                });

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return Redirect(returnUrl);

            if (user.Role == UserRole.SuperAdmin)
                return Redirect("/sa/tenants");

            return Redirect($"/{tenant!.Slug}/dashboard");
        }

        [HttpPost("/account/logout")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }
    }
}
