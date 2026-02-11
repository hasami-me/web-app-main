using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MaintenanceWebApi.Data;
using MaintenanceWebApi.ViewModels.Requests;
using System.Security.Claims;
using MaintenanceWebApi.Models.Entities;
using MaintenanceWebApi.Services;
using System.Reflection;
using MaintenanceWebApi.Models.DTOs.Maintenance;

namespace MaintenanceWebApi.Controllers
{
    [Authorize]
    [Route("{tenantSlug}/requests")]
    public class RequestsController : Controller
    {
        private readonly ApplicationDbContext _db;
        private readonly MaintenanceService _maintenanceService;

        public RequestsController(ApplicationDbContext db, MaintenanceService maintenanceService)
        {
            _db = db;
            _maintenanceService = maintenanceService;
        }

        // GET: /{tenantSlug}/requests
        [HttpGet("")]
        public async Task<IActionResult> Index(string tenantSlug, string? status = null, string? q = null, string? view = null)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("userId");
            _ = int.TryParse(userIdStr, out var uid);

            var isAdmin = User.IsInRole(UserRole.Admin);
            var isStaff = User.IsInRole(UserRole.Staff);


            var query = _db.MaintenanceRequests
                .AsNoTracking()
                .Include(r => r.User)
                .OrderByDescending(r => r.CreatedAt)
                .AsQueryable();

            if (!isAdmin && !isStaff)
            {
                query = query.Where(r => r.UserId == uid);
            }
            else if (isStaff && !isAdmin)
            {
                if (string.Equals(view, "assigned", StringComparison.OrdinalIgnoreCase))
                    query = query.Where(r => r.AssignedToUserId == uid);
                else
                    query = query.Where(r => r.AssignedToUserId == uid || r.UserId == uid);
            }

            if (!string.IsNullOrWhiteSpace(status))
            {
                // You store status as string constants (RequestStatus), but you were doing r.Status.ToString()
                // Keep your comparison style consistent:
                query = query.Where(r => r.Status == status);
            }

            if (!string.IsNullOrWhiteSpace(q))
            {
                q = q.Trim();
                query = query.Where(r =>
                    r.Title.Contains(q) ||
                    r.Description.Contains(q) ||
                    (r.Location != null && r.Location.Contains(q)));
            }

            var items = await query
                .Take(200)
                .Select(r => new RequestListItemVm
                {
                    Id = r.Id,
                    Title = r.Title,
                    Category = r.Category,
                    Priority = r.Priority,
                    Status = r.Status,
                    Location = r.Location,
                    RequestedBy = r.User != null ? r.User.FullName : null,
                    CreatedAt = r.CreatedAt
                })
                .ToListAsync();

            ViewBag.Status = status;
            ViewBag.Q = q;

            ViewBag.StatusOptions = items
                .Select(i => i.Status)
                .Distinct()
                .OrderBy(s => s)
                .ToList();

            ViewData["tenantSlug"] = tenantSlug;
            return View(items);
        }

        // GET: /{tenantSlug}/requests/new
        [HttpGet("new")]
        public IActionResult New(string tenantSlug)
        {
            ViewData["tenantSlug"] = tenantSlug;
            return View("New", new RequestCreateVm());
        }

        // POST: /{tenantSlug}/requests/new
        [ValidateAntiForgeryToken]
        [HttpPost("new")]
        public async Task<IActionResult> New(string tenantSlug, RequestCreateVm vm)
        {
            if (!ModelState.IsValid)
            {
                ViewData["tenantSlug"] = tenantSlug;
                return View("New", vm);
            }

            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdStr, out var userId))
                return Unauthorized();

            var category = string.IsNullOrWhiteSpace(vm.Category) ? "Electrical" : vm.Category.Trim();
            var priority = string.IsNullOrWhiteSpace(vm.Priority) ? "Medium" : vm.Priority.Trim();

            var dto = new CreateMaintenanceRequest
            {
                Title = vm.Title.Trim(),
                Description = vm.Description.Trim(),
                Category = category,
                Priority = priority,
                Location = vm.Location?.Trim(),
                Notes = null,
                ScheduledDate = null
            };

            var result = await _maintenanceService.CreateRequestAsync(userId, dto);
            if (!result.Success || result.Request == null)
            {
                TempData["Err"] = result.Message ?? "Could not create request.";
                ViewData["tenantSlug"] = tenantSlug;
                return View("New", vm);
            }

            return Redirect($"/{tenantSlug}/requests/{result.Request.Id}");
        }

        // GET: /{tenantSlug}/requests/{id}
        [HttpGet("{id:int}")]
        public async Task<IActionResult> Details(string tenantSlug, int id)
        {
            var r = await _db.MaintenanceRequests
                .AsNoTracking()
                .Include(x => x.User)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (r == null) return NotFound();

            // Regular users can only view their own requests
            if (!User.IsInRole(UserRole.Admin) && !User.IsInRole(UserRole.Staff))
            {
                var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!int.TryParse(userIdStr, out var uid) || r.UserId != uid)
                    return Forbid();
            }

            var vm = new RequestDetailsVm
            {
                Id = r.Id,
                Title = r.Title,
                Description = r.Description,
                Category = r.Category,
                Priority = r.Priority,
                Status = r.Status,
                Location = r.Location,
                ImageUrl = r.ImageUrl,
                RequestedBy = r.User?.FullName ?? r.User?.Email,
                CreatedAt = r.CreatedAt,
                Rating = r.Rating,
                Feedback = r.Feedback,
                CanSubmitFeedback = r.Status == RequestStatus.Completed &&
                                    (r.Rating == null && string.IsNullOrWhiteSpace(r.Feedback)),

                StatusOptions = GetStatusOptions(),
                NewStatus = r.Status
            };

            ViewData["tenantSlug"] = tenantSlug;
            return View("Details", vm);
        }

        private static List<string> GetStatusOptions()
        {
            return typeof(RequestStatus)
                .GetFields(BindingFlags.Public | BindingFlags.Static | BindingFlags.FlattenHierarchy)
                .Where(f => f.IsLiteral && !f.IsInitOnly && f.FieldType == typeof(string))
                .Select(f => (string)f.GetRawConstantValue()!)
                .Distinct()
                .OrderBy(s => s)
                .ToList();
        }

        // POST: /{tenantSlug}/requests/{id}/status
        [ValidateAntiForgeryToken]
        [Authorize(Roles = UserRole.Admin + "," + UserRole.Staff)]
        [HttpPost("{id:int}/status")]
        public async Task<IActionResult> UpdateStatus(string tenantSlug, int id, [FromForm] UpdateStatusVm vm)
        {
            var req = await _db.MaintenanceRequests
                .Include(r => r.User)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (req == null) return NotFound();

            var allowed = GetStatusOptions();
            if (string.IsNullOrWhiteSpace(vm.NewStatus) || !allowed.Contains(vm.NewStatus))
            {
                TempData["Err"] = "Invalid status selected.";
                return Redirect($"/{tenantSlug}/requests/{id}");
            }

            var dto = new AdminStatusUpdateRequest
            {
                Status = vm.NewStatus,
                Notes = req.Notes,
                ScheduledDate = req.ScheduledDate,
                AssignedToUserId = req.AssignedToUserId
            };

            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            _ = int.TryParse(userIdStr, out var performedByUserId);

            var result = await _maintenanceService.UpdateStatusAsync(id, performedByUserId, dto);
            if (!result.Success)
            {
                TempData["Err"] = result.Message ?? "Could not update status.";
                return Redirect($"/{tenantSlug}/requests/{id}");
            }

            TempData["Ok"] = $"Status updated to {vm.NewStatus}.";
            return Redirect($"/{tenantSlug}/requests/{id}");
        }

        // POST: /{tenantSlug}/requests/{id}/feedback
        [ValidateAntiForgeryToken]
        [HttpPost("{id:int}/feedback")]
        public async Task<IActionResult> SubmitFeedback(string tenantSlug, int id, [FromForm] int rating, [FromForm] string? feedback)
        {
            var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (!int.TryParse(userIdStr, out var userId))
                return Unauthorized();

            var dto = new SubmitFeedbackRequest
            {
                Rating = rating,
                Feedback = feedback
            };

            var isAdmin = User.IsInRole(UserRole.Admin);

            var result = await _maintenanceService.SubmitFeedbackAsync(id, userId, isAdmin, dto);
            TempData[result.Success ? "Ok" : "Err"] =
                result.Message ?? (result.Success ? "Feedback submitted." : "Could not submit feedback.");

            return Redirect($"/{tenantSlug}/requests/{id}");
        }
    }
}
