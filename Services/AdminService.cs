using MaintenanceWebApi.Data;
using MaintenanceWebApi.Models.DTOs.Maintenance;
using MaintenanceWebApi.Models.Entities;
using MaintenanceWebApi.Tenancy;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MaintenanceWebApi.Services;

/// <summary>
/// Service for admin-specific operations
/// </summary>
public class AdminService
{
    private readonly ApplicationDbContext _context;
    private readonly MaintenanceService _maintenanceService;
    private readonly ILogger<AdminService> _logger;
    private readonly ITenantContext _tenantContext;

    public AdminService(
        ApplicationDbContext context,
        MaintenanceService maintenanceService,
        ILogger<AdminService> logger, ITenantContext tenantContext)
    {
        _context = context;
        _maintenanceService = maintenanceService;
        _logger = logger;
        _tenantContext = tenantContext;
    }

    /// <summary>
    /// Get all users (admin)
    /// </summary>
    public async Task<List<User>> GetAllUsersAsync()
    {
        return await _context.Users
            .OrderByDescending(u => u.CreatedAt)
            .ToListAsync();
    }

    /// <summary>
    /// Get user by ID (admin)
    /// </summary>
    public async Task<User?> GetUserByIdAsync(int id)
    {
        return await _context.Users.FindAsync(id);
    }

    /// <summary>
    /// Update user status (admin)
    /// </summary>
    public async Task<(bool Success, string? Message)> UpdateUserStatusAsync(int userId, bool isActive)
    {
        try
        {
            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return (false, "User not found");
            }

            user.IsActive = isActive;
            user.UpdatedAt = DateTime.UtcNow;

            _context.Users.Update(user);
            await _context.SaveChangesAsync();

            _logger.LogInformation("User {UserId} status updated to {Status} by admin", userId, isActive);

            return (true, $"User {(isActive ? "activated" : "deactivated")} successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating user status {UserId}", userId);
            return (false, "An error occurred while updating user status");
        }
    }

    /// <summary>
    /// Get all pending requests (admin)
    /// </summary>
    public async Task<MaintenanceRequestListResponse> GetPendingRequestsAsync(MaintenanceRequestFilter filter)
    {
        filter.Status = RequestStatus.Pending;
        return await _maintenanceService.GetAllRequestsAsync(filter);
    }

    /// <summary>
    /// Assign request to staff member
    /// </summary>
    public async Task<(bool Success, string? Message)> AssignRequestAsync(
        int requestId, int? assignedToUserId)
    {
        try
        {
            var request = await _context.MaintenanceRequests.FindAsync(requestId);
            if (request == null)
            {
                return (false, "Request not found");
            }

            if (assignedToUserId.HasValue)
            {
                var staff = await _context.Users
                    .FirstOrDefaultAsync(u => u.Id == assignedToUserId.Value && u.IsActive);
                
                if (staff == null)
                {
                    return (false, "Staff member not found or inactive");
                }
            }

            request.AssignedToUserId = assignedToUserId;
            request.UpdatedAt = DateTime.UtcNow;

            _context.MaintenanceRequests.Update(request);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Request {RequestId} assigned to user {AssignedToUserId}", 
                requestId, assignedToUserId);

            return (true, "Request assigned successfully");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error assigning request {RequestId}", requestId);
            return (false, "An error occurred while assigning the request");
        }
    }

    /// <summary>
    /// Get request statistics
    /// </summary>
    public async Task<RequestStatistics> GetDashboardStatisticsAsync()
    {
        return await _maintenanceService.GetStatisticsAsync();
    }

    /// <summary>
    /// Get users with most requests
    /// </summary>
    public async Task<List<UserRequestCount>> GetTopUsersByRequestsAsync(int count = 10)
    {
        return await _context.Users
            .Where(u => u.IsActive)
            .Select(u => new UserRequestCount
            {
                UserId = u.Id,
                FullName = u.FullName,
                Email = u.Email,
                TotalRequests = u.MaintenanceRequests.Count(),
                PendingRequests = u.MaintenanceRequests.Count(r => r.Status == RequestStatus.Pending),
                CompletedRequests = u.MaintenanceRequests.Count(r => r.Status == RequestStatus.Completed)
            })
            .OrderByDescending(x => x.TotalRequests)
            .Take(count)
            .ToListAsync();
    }

    /// <summary>
    /// Get recent activities
    /// </summary>
    public async Task<List<ActivityLog>> GetRecentActivitiesAsync(int count = 50)
    {
        var recentRequests = await _context.MaintenanceRequests
            .Include(r => r.User)
            .Include(r => r.AssignedToUser)
            .OrderByDescending(r => r.UpdatedAt)
            .Take(count)
            .Select(r => new ActivityLog
            {
                Id = r.Id,
                Type = "Request",
                Action = $"Request {r.Status}",
                Description = r.Title,
                UserName = r.User!.FullName,
                TargetUserName = r.AssignedToUser != null ? r.AssignedToUser.FullName : null,
                Timestamp = r.UpdatedAt,
                Details = $"Category: {r.Category}, Priority: {r.Priority}"
            })
            .ToListAsync();

        return recentRequests;
    }
}

/// <summary>
/// DTO for user request count
/// </summary>
public class UserRequestCount
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public int TotalRequests { get; set; }
    public int PendingRequests { get; set; }
    public int CompletedRequests { get; set; }
}

/// <summary>
/// DTO for activity log
/// </summary>
public class ActivityLog
{
    public int Id { get; set; }
    public string Type { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string UserName { get; set; } = string.Empty;
    public string? TargetUserName { get; set; }
    public DateTime Timestamp { get; set; }
    public string Details { get; set; } = string.Empty;
}

