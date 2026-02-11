using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MaintenanceWebApi.Data;
using MaintenanceWebApi.Models.Entities;
using MaintenanceWebApi.ViewModels.Admin;
using MaintenanceWebApi.Services;
using System.Reflection;
using System.Security.Claims;
using MaintenanceWebApi.Models.DTOs.Maintenance;

namespace MaintenanceWebApi.Controllers
{
    [Authorize]
    [Route("{tenantSlug}/admin/requests")]
    public class AdminRequestDetailsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly MaintenanceService _maintenanceService;

        public AdminRequestDetailsController(ApplicationDbContext db, MaintenanceService maintenanceService)
        {
            _db = db;
            _maintenanceService = maintenanceService;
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

        private int? CurrentUserId()
        {
            var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("userId");
            if (!int.TryParse(idStr, out var id))
                throw new UnauthorizedAccessException("Missing user id claim.");
            return id;
        }

        private int CurrentUserIdOrThrow()
        {
            var idStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("userId");
            if (!int.TryParse(idStr, out var id))
                throw new UnauthorizedAccessException("Missing user id claim.");
            return id;
        }


        // GET: /{tenantSlug}/admin/requests/{id}
        [HttpGet("{id:int}")]
        public async Task<IActionResult> Details(string tenantSlug, int id)
        {
            if (!IsAdmin()) return Forbid();

            var r = await _db.MaintenanceRequests
                .AsNoTracking()
                .Include(x => x.User)
                .Include(x => x.AssignedToUser)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (r == null) return NotFound();

            var activities = await _db.Set<RequestActivity>()
                .AsNoTracking()
                .Where(a => a.MaintenanceRequestId == id)
                .Include(a => a.CreatedByUser)
                .OrderByDescending(a => a.CreatedAt)
                .Take(200)
                .Select(a => new ActivityRowVm
                {
                    Id = a.Id,
                    Type = a.Type,
                    Message = a.Message,
                    CreatedBy = a.CreatedByUser != null ? (a.CreatedByUser.FullName ?? a.CreatedByUser.Email) : null,
                    CreatedAt = a.CreatedAt
                })
                .ToListAsync();

            var vm = new AdminRequestDetailsVm
            {
                Id = r.Id,
                Title = r.Title,
                Description = r.Description,
                Category = r.Category,
                Priority = r.Priority,
                Status = r.Status,
                Location = r.Location,
                ImageUrl = r.ImageUrl,
                RequestedBy = r.User != null ? (r.User.FullName ?? r.User.Email) : null,
                AssignedTo = r.AssignedToUser != null ? (r.AssignedToUser.FullName ?? r.AssignedToUser.Email) : null,
                AssignedToUserId = r.AssignedToUserId,
                CreatedAt = r.CreatedAt,

                StatusOptions = GetStatusOptions(),
                AssignableUsers = await _db.Users.AsNoTracking()
                    .Where(u => u.IsActive && u.Role == UserRole.Staff)
                    .OrderBy(u => u.FullName)
                    .Select(u => new AdminUserOptionVm
                    {
                        Id = u.Id,
                        Label = (u.FullName ?? u.Email) + " (" + u.Email + ")"
                    })
                    .ToListAsync(),

                Timeline = activities,
                NewStatus = r.Status,
                NewAssignedToUserId = r.AssignedToUserId
            };

            ViewData["tenantSlug"] = tenantSlug;
            return View("~/Views/AdminRequests/Details.cshtml", vm);
        }

        // POST: /{tenantSlug}/admin/requests/{id}/notes
        [ValidateAntiForgeryToken]
        [HttpPost("{id:int}/notes")]
        public async Task<IActionResult> AddNote(string tenantSlug, int id, [FromForm] AddRequestNoteVm vm)
        {
            if (!IsAdmin()) return Forbid();

            if (!ModelState.IsValid || string.IsNullOrWhiteSpace(vm.Message))
            {
                TempData["Err"] = "Note is required.";
                return Redirect($"/{tenantSlug}/admin/requests/{id}");
            }

            var performedByStr = User.FindFirstValue(System.Security.Claims.ClaimTypes.NameIdentifier)
                              ?? User.FindFirstValue("userId");

            if (!int.TryParse(performedByStr, out var performedByUserId))
                return Unauthorized();

            // ✅ fetch the request so we can copy TenantId (guaranteed valid)
            var req = await _db.MaintenanceRequests
                .AsNoTracking()
                .FirstOrDefaultAsync(r => r.Id == id);

            if (req == null) return NotFound();

            var activity = new RequestActivity
            {
                MaintenanceRequestId = id,
                TenantId = req.TenantId,                 // ✅ FIX: required for FK
                Type = RequestActivityType.Note,
                Message = vm.Message.Trim(),
                CreatedByUserId = performedByUserId,     // ✅ FIX: never null
                CreatedAt = DateTime.UtcNow
            };

            _db.RequestActivities.Add(activity); // (or _db.Set<RequestActivity>().Add(activity);)
            await _db.SaveChangesAsync();

            TempData["Ok"] = "Note added.";
            return Redirect($"/{tenantSlug}/admin/requests/{id}");
        }


        // POST: /{tenantSlug}/admin/requests/{id}/status
        [ValidateAntiForgeryToken]
        [HttpPost("{id:int}/status")]
        public async Task<IActionResult> UpdateStatus(string tenantSlug, int id, [FromForm] UpdateRequestStatusVm vm)
        {
            if (!IsAdmin()) return Forbid();

            var allowed = GetStatusOptions();
            if (string.IsNullOrWhiteSpace(vm.NewStatus) || (allowed.Count > 0 && !allowed.Contains(vm.NewStatus)))
            {
                TempData["Err"] = "Invalid status selected.";
                return Redirect($"/{tenantSlug}/admin/requests/{id}");
            }

            var req = await _db.MaintenanceRequests
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (req == null) return NotFound();

            // Build DTO for your service call
            var meId = CurrentUserId();
            if (meId == null)
            {
                TempData["Err"] = "Could not resolve current user.";
                return Redirect($"/{tenantSlug}/admin/requests/{id}");
            }

            var dto = new AdminStatusUpdateRequest
            {
                Status = vm.NewStatus,
                AssignedToUserId = req.AssignedToUserId,
                Notes = req.Notes,
                ScheduledDate = req.ScheduledDate
            };

            var result = await _maintenanceService.UpdateStatusAsync(id, meId.Value, dto);
            if (!result.Success)
            {
                TempData["Err"] = result.Message ?? "Could not update status.";
                return Redirect($"/{tenantSlug}/admin/requests/{id}");
            }

            TempData["Ok"] = "Status updated.";
            return Redirect($"/{tenantSlug}/admin/requests/{id}");
        }

        // POST: /{tenantSlug}/admin/requests/{id}/assign
        [ValidateAntiForgeryToken]
        [HttpPost("{id:int}/assign")]
        public async Task<IActionResult> Assign(string tenantSlug, int id, [FromForm] AssignRequestVm vm)
        {
            if (!IsAdmin()) return Forbid();

            var performedByUserId = CurrentUserIdOrThrow();

            var req = await _db.MaintenanceRequests.FirstOrDefaultAsync(r => r.Id == id);
            if (req == null) return NotFound();

            string message;

            if (vm.AssignedToUserId.HasValue)
            {
                // must exist + active (tenant filter ensures same tenant)
                var user = await _db.Users.AsNoTracking()
                    .FirstOrDefaultAsync(u => u.Id == vm.AssignedToUserId.Value);

                if (user == null || !user.IsActive)
                {
                    TempData["Err"] = "Selected assignee not found or inactive.";
                    return Redirect($"/{tenantSlug}/admin/requests/{id}");
                }

                req.AssignedToUserId = vm.AssignedToUserId;
                message = $"Assigned to {user.FullName ?? user.Email}.";
            }
            else
            {
                req.AssignedToUserId = null;
                message = "Unassigned.";
            }

            req.UpdatedAt = DateTime.UtcNow;

            _db.Add(new RequestActivity
            {
                MaintenanceRequestId = id,
                Type = RequestActivityType.Assigned,
                Message = message,
                CreatedByUserId = performedByUserId, // ✅ NEVER NULL now
                CreatedAt = DateTime.UtcNow,
                TenantId = req.TenantId
            });

            await _db.SaveChangesAsync();

            TempData["Ok"] = "Assignment updated.";
            return Redirect($"/{tenantSlug}/admin/requests/{id}");
        }
    }
}
