using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MaintenanceWebApi.Data;
using MaintenanceWebApi.ViewModels.Admin;

namespace MaintenanceWebApi.Controllers
{
    [Authorize]
    [Route("{tenantSlug}/admin")]
    public class AdminDashboardController : Controller
    {
        private readonly ApplicationDbContext _db;

        public AdminDashboardController(ApplicationDbContext db)
        {
            _db = db;
        }

        private bool IsAdmin() => User.IsInRole("Admin");

        // ✅ Tenant-scoped routes
        // GET: /{tenantSlug}/admin
        // GET: /{tenantSlug}/admin/dashboard
        [HttpGet("")]
        [HttpGet("dashboard")]
        public async Task<IActionResult> Index(string tenantSlug)
        {
            if (!IsAdmin()) return Forbid();

            var now = DateTime.UtcNow;

            var rows = await _db.MaintenanceRequests
                .AsNoTracking()
                .Select(r => new { r.Status, r.Priority, r.Category, r.CreatedAt })
                .ToListAsync();

            var vm = new AdminDashboardVm
            {
                TotalRequests = rows.Count,
                GeneratedAtUtc = now
            };

            vm.ByStatus = rows
                .GroupBy(x => x.Status ?? "Unknown")
                .ToDictionary(g => g.Key, g => g.Count());

            vm.ByPriority = rows
                .GroupBy(x => x.Priority ?? "Unknown")
                .ToDictionary(g => g.Key, g => g.Count());

            vm.ByCategory = rows
                .GroupBy(x => x.Category ?? "Unknown")
                .ToDictionary(g => g.Key, g => g.Count());

            vm.ClosedRequests = rows.Count(x =>
                (x.Status ?? "").Contains("Completed", StringComparison.OrdinalIgnoreCase) ||
                (x.Status ?? "").Contains("Closed", StringComparison.OrdinalIgnoreCase));

            vm.OpenRequests = vm.TotalRequests - vm.ClosedRequests;

            foreach (var r in rows)
            {
                var ageDays = (now - r.CreatedAt).TotalDays;
                if (ageDays <= 2) vm.Age0to2++;
                else if (ageDays <= 7) vm.Age3to7++;
                else if (ageDays <= 30) vm.Age8to30++;
                else vm.Age31Plus++;
            }

            // ✅ Keep slug available for any views/partials that need it
            ViewData["tenantSlug"] = tenantSlug;

            return View("~/Views/Admin/Dashboard.cshtml", vm);
        }
    }
}
