using MaintenanceWebApi.Configuration;
using MaintenanceWebApi.Data;
using MaintenanceWebApi.Models.Entities;
using MaintenanceWebApi.ViewModels.User;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Security.Claims;

namespace MaintenanceWebApi.Controllers;

[Authorize]
[Route("{tenantSlug}/dashboard")]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _db;
    private readonly SlaSettings _sla;

    public DashboardController(ApplicationDbContext db, IOptions<SlaSettings> sla)
    {
        _db = db;
        _sla = sla.Value;
    }

    [HttpGet("")]
    public async Task<IActionResult> Index(string tenantSlug)
    {
        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("userId");
        if (!int.TryParse(userIdStr, out var userId))
            return Unauthorized();

        var now = DateTime.UtcNow;

        // Tenant isolation: if you implemented global query filters in DbContext,
        // this is already tenant-scoped automatically.
        var isAdmin = User.IsInRole(UserRole.Admin);
        var isStaff = User.IsInRole(UserRole.Staff);

        var reqQuery = _db.MaintenanceRequests
            .AsNoTracking()
            .OrderByDescending(r => r.CreatedAt)
            .AsQueryable();

        if (!isAdmin && !isStaff)
        {
            // normal user: requests I created
            reqQuery = reqQuery.Where(r => r.UserId == userId);
        }
        else if (isStaff && !isAdmin)
        {
            // staff: requests assigned to me (and also ones I created)
            reqQuery = reqQuery.Where(r => r.AssignedToUserId == userId || r.UserId == userId);
        }
        // admin: leave as-is (sees all in tenant)

        var requests = await reqQuery.ToListAsync();


        var total = requests.Count;
        var completed = requests.Count(r => r.Status == RequestStatus.Completed);
        var open = total - completed;

        // First response time (hours)
        var firstResponseHours = requests
            .Where(r => r.FirstResponseAt.HasValue)
            .Select(r => (r.FirstResponseAt!.Value - r.CreatedAt).TotalHours)
            .ToList();

        // Resolution time (hours)
        var resolutionHours = requests
            .Where(r => r.CompletedAt.HasValue)
            .Select(r => (r.CompletedAt!.Value - r.CreatedAt).TotalHours)
            .ToList();

        // SLA overdue (counts)
        var overdueFirstResponse = requests.Count(r =>
            r.Status != RequestStatus.Completed &&
            !r.FirstResponseAt.HasValue &&
            (now - r.CreatedAt).TotalMinutes > _sla.GetFirstResponseMinutes(r.Priority));

        var overdueResolution = requests.Count(r =>
            r.Status != RequestStatus.Completed &&
            (now - r.CreatedAt).TotalMinutes > _sla.GetResolutionMinutes(r.Priority));

        // Ratings
        var ratings = requests.Where(r => r.Rating.HasValue).Select(r => (double)r.Rating!.Value).ToList();
        var avgRating = ratings.Count == 0 ? 0 : ratings.Average();

        var feedbackRate = completed == 0
            ? 0
            : (double)requests.Count(r => r.Status == RequestStatus.Completed && r.Rating.HasValue) / completed * 100.0;

        var vm = new UserDashboardVm
        {
            UserName = User.Identity?.Name ?? "User",
            TotalRequests = total,
            OpenRequests = open,
            CompletedRequests = completed,
            OverdueFirstResponse = overdueFirstResponse,
            OverdueResolution = overdueResolution,
            AvgFirstResponseHours = firstResponseHours.Count == 0 ? 0 : firstResponseHours.Average(),
            AvgResolutionHours = resolutionHours.Count == 0 ? 0 : resolutionHours.Average(),
            AvgRating = avgRating,
            FeedbackRatePercent = feedbackRate,
            RecentRequests = requests.Take(10).Select(r => new UserRequestRowVm
            {
                Id = r.Id,
                Title = r.Title,
                Priority = r.Priority,
                Status = r.Status,
                CreatedAt = r.CreatedAt,
                CompletedAt = r.CompletedAt
            }).ToList()
        };

        ViewData["tenantSlug"] = tenantSlug;
        return View("Index", vm);
    }
}
