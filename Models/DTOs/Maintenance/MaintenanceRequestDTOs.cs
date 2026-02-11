using MaintenanceWebApi.Models.Entities;
using System.ComponentModel.DataAnnotations;

namespace MaintenanceWebApi.Models.DTOs.Maintenance;

/// <summary>
/// DTO for creating a new maintenance request
/// </summary>
public class CreateMaintenanceRequest
{
    [Required(ErrorMessage = "Title is required")]
    [MinLength(5, ErrorMessage = "Title must be at least 5 characters")]
    [MaxLength(200, ErrorMessage = "Title cannot exceed 200 characters")]
    public string Title { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "Category is required")]
    public string Category { get; set; } = RequestCategory.General;
    
    [Required(ErrorMessage = "Description is required")]
    [MinLength(20, ErrorMessage = "Description must be at least 20 characters")]
    [MaxLength(5220, ErrorMessage = "Description cannot exceed 5220 characters")]
    public string Description { get; set; } = string.Empty;
    
    [Required(ErrorMessage = "Priority is required")]
    public string Priority { get; set; } = RequestPriority.Medium;
    
    [MaxLength(255, ErrorMessage = "Location cannot exceed 255 characters")]
    public string? Location { get; set; }
    
    [MaxLength(1000, ErrorMessage = "Notes cannot exceed 1000 characters")]
    public string? Notes { get; set; }
    
    public DateTime? ScheduledDate { get; set; }
}

/// <summary>
/// DTO for updating a maintenance request
/// </summary>
public class UpdateMaintenanceRequest
{
    [MinLength(5, ErrorMessage = "Title must be at least 5 characters")]
    [MaxLength(200, ErrorMessage = "Title cannot exceed 200 characters")]
    public string? Title { get; set; }
    
    public string? Category { get; set; }
    
    [MinLength(20, ErrorMessage = "Description must be at least 20 characters")]
    [MaxLength(5220, ErrorMessage = "Description cannot exceed 5220 characters")]
    public string? Description { get; set; }
    
    public string? Priority { get; set; }
    
    public string? Status { get; set; }
    
    [MaxLength(255, ErrorMessage = "Location cannot exceed 255 characters")]
    public string? Location { get; set; }
    
    [MaxLength(1000, ErrorMessage = "Notes cannot exceed 1000 characters")]
    public string? Notes { get; set; }
    
    public DateTime? ScheduledDate { get; set; }
}

/// <summary>
/// DTO for maintenance request response
/// </summary>
public class MaintenanceRequestResponse
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string UserEmail { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? Location { get; set; }
    public string? ImageUrl { get; set; }
    public string? Notes { get; set; }
    public DateTime? ScheduledDate { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public string? AssignedToUserName { get; set; }
    public int? Rating { get; set; }
    public string? Feedback { get; set; }
    public bool IsActive { get; set; }
}

/// <summary>
/// DTO for filtering maintenance requests
/// </summary>
public class MaintenanceRequestFilter
{
    public string? Status { get; set; }
    public string? Priority { get; set; }
    public string? Category { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public int? UserId { get; set; }
    public string? SearchTerm { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
    public string SortBy { get; set; } = "CreatedAt";
    public string SortOrder { get; set; } = "desc";
}

/// <summary>
/// DTO for paginated maintenance request list
/// </summary>
public class MaintenanceRequestListResponse
{
    public List<MaintenanceRequestResponse> Requests { get; set; } = new();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public bool HasPreviousPage { get; set; }
    public bool HasNextPage { get; set; }
}

/// <summary>
/// DTO for admin status update
/// </summary>
public class AdminStatusUpdateRequest
{
    [Required(ErrorMessage = "Status is required")]
    public string Status { get; set; } = string.Empty;
    
    [MaxLength(1000, ErrorMessage = "Notes cannot exceed 1000 characters")]
    public string? Notes { get; set; }
    
    public int? AssignedToUserId { get; set; }
    
    public DateTime? ScheduledDate { get; set; }
}

/// <summary>
/// DTO for user feedback/rating
/// </summary>
public class SubmitFeedbackRequest
{
    [Required(ErrorMessage = "Rating is required")]
    [Range(1, 5, ErrorMessage = "Rating must be between 1 and 5")]
    public int Rating { get; set; }
    
    [MaxLength(1000, ErrorMessage = "Feedback cannot exceed 1000 characters")]
    public string? Feedback { get; set; }
}

/// <summary>
/// DTO for request statistics (admin dashboard)
/// </summary>
public class RequestStatistics
{
    public int TotalRequests { get; set; }
    public int PendingRequests { get; set; }
    public int InProgressRequests { get; set; }
    public int CompletedRequests { get; set; }
    public int CancelledRequests { get; set; }
    public int CriticalPriorityRequests { get; set; }
    public int HighPriorityRequests { get; set; }
    public double AverageResolutionTimeHours { get; set; }
    public Dictionary<string, int> RequestsByCategory { get; set; } = new();
    public Dictionary<string, int> RequestsByStatus { get; set; } = new();
    public Dictionary<string, int> RequestsByPriority { get; set; } = new();
    public List<MonthlyRequestCount> MonthlyTrend { get; set; } = new();
}

/// <summary>
/// DTO for monthly request count
/// </summary>
public class MonthlyRequestCount
{
    public string Month { get; set; } = string.Empty;
    public int Count { get; set; }
}

