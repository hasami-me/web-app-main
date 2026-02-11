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
    [Route("{tenantSlug}/admin")]
    public class AdminController : Controller
    {
        private readonly ApplicationDbContext _db;

        public AdminController(ApplicationDbContext db)
        {
            _db = db;
        }

        private bool IsAdmin() => User.IsInRole("Admin");

        private static List<string> ReadConstStrings(Type t) =>
            t.GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
             .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
             .Select(f => (string)f.GetRawConstantValue()!)
             .Distinct()
             .OrderBy(x => x)
             .ToList();

        private static List<string> GetStatusOptions() => ReadConstStrings(typeof(RequestStatus));

        // GET: /{tenantSlug}/admin/requests
        [HttpGet("requests")]
        public async Task<IActionResult> Requests(
            string tenantSlug,
            string? q = null,
            string? status = null,
            string? priority = null,
            string? category = null)
        {
            if (!IsAdmin()) return Forbid();

            var baseQuery = _db.MaintenanceRequests
                .AsNoTracking()
                .Include(r => r.User)
                .Include(r => r.AssignedToUser)
                .Include(r => r.Tenant)
                .OrderByDescending(r => r.CreatedAt)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(status))
                baseQuery = baseQuery.Where(r => r.Status == status);

            if (!string.IsNullOrWhiteSpace(priority))
                baseQuery = baseQuery.Where(r => r.Priority == priority);

            if (!string.IsNullOrWhiteSpace(category))
                baseQuery = baseQuery.Where(r => r.Category == category);

            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                baseQuery = baseQuery.Where(r =>
                    r.Title.Contains(q) ||
                    r.Description.Contains(q) ||
                    (r.Location != null && r.Location.Contains(q)));
            }

            var requests = await baseQuery
                .Take(500)
                .Select(r => new AdminRequestRowVm
                {
                    Id = r.Id,
                    Title = r.Title,
                    Category = r.Category,
                    Priority = r.Priority,
                    Status = r.Status,
                    Location = r.Location,
                    RequestedBy = r.User != null ? (r.User.FullName ?? r.User.Email) : null,
                    AssignedTo = r.AssignedToUser != null ? (r.AssignedToUser.FullName ?? r.AssignedToUser.Email) : null,
                    AssignedToUserId = r.AssignedToUserId,
                    CreatedAt = r.CreatedAt,
                    TenantName = r.Tenant != null ? r.Tenant.Name : null
                })
                .ToListAsync();

            var vm = new AdminRequestsIndexVm
            {
                Q = q,
                Status = status,
                Priority = priority,
                Category = category,

                StatusOptions = GetStatusOptions().Count > 0
                    ? GetStatusOptions()
                    : requests.Select(x => x.Status).Distinct().OrderBy(x => x).ToList(),

                PriorityOptions = requests.Select(x => x.Priority).Distinct().OrderBy(x => x).ToList(),
                CategoryOptions = requests.Select(x => x.Category).Distinct().OrderBy(x => x).ToList(),

                AssignableUsers = await _db.Users
                    .AsNoTracking()
                    .Where(u => u.IsActive && u.Role == UserRole.Staff)
                    .OrderBy(u => u.FullName)
                    .Select(u => new AdminUserOptionVm
                    {
                        Id = u.Id,
                        Label = (u.FullName ?? u.Email) + " (" + u.Email + ")"
                    })
                    .ToListAsync(),

                Requests = requests
            };

            ViewData["tenantSlug"] = tenantSlug;
            return View("Requests", vm);
        }

        //// POST: /{tenantSlug}/admin/requests/{id}/status
        //[ValidateAntiForgeryToken]
        //[HttpPost("requests/{id:int}/status")]
        //public async Task<IActionResult> UpdateRequestStatus(string tenantSlug, int id, [FromForm] UpdateRequestStatusVm form)
        //{
        //    if (!IsAdmin()) return Forbid();

        //    var allowed = GetStatusOptions();
        //    if (string.IsNullOrWhiteSpace(form.NewStatus) || (allowed.Count > 0 && !allowed.Contains(form.NewStatus)))
        //    {
        //        TempData["Err"] = "Invalid status selected.";
        //        return Redirect($"/{tenantSlug}/admin/requests");
        //    }

        //    var req = await _db.MaintenanceRequests.FirstOrDefaultAsync(x => x.Id == id);
        //    if (req == null) return NotFound();

        //    req.Status = form.NewStatus;
        //    req.UpdatedAt = DateTime.UtcNow;

        //    await _db.SaveChangesAsync();

        //    TempData["Ok"] = $"Request #{id} status updated to {form.NewStatus}.";
        //    return Redirect($"/{tenantSlug}/admin/requests");
        //}

        //// POST: /{tenantSlug}/admin/requests/{id}/assign
        //[ValidateAntiForgeryToken]
        //[HttpPost("requests/{id:int}/assign")]
        //public async Task<IActionResult> AssignRequest(string tenantSlug, int id, [FromForm] AssignRequestVm form)
        //{
        //    if (!IsAdmin()) return Forbid();

        //    var req = await _db.MaintenanceRequests.FirstOrDefaultAsync(x => x.Id == id);
        //    if (req == null) return NotFound();

        //    if (form.AssignedToUserId.HasValue)
        //    {
        //        var userExists = await _db.Users.AnyAsync(u => u.Id == form.AssignedToUserId.Value && u.IsActive);
        //        if (!userExists)
        //        {
        //            TempData["Err"] = "Selected assignee not found or inactive.";
        //            return Redirect($"/{tenantSlug}/admin/requests");
        //        }
        //    }

        //    req.AssignedToUserId = form.AssignedToUserId;
        //    req.UpdatedAt = DateTime.UtcNow;

        //    await _db.SaveChangesAsync();

        //    TempData["Ok"] = form.AssignedToUserId.HasValue
        //        ? $"Request #{id} assigned."
        //        : $"Request #{id} unassigned.";

        //    return Redirect($"/{tenantSlug}/admin/requests");
        //}
    }
}
