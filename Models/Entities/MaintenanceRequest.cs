using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;


namespace MaintenanceWebApi.Models.Entities;

/// <summary>
/// Represents a maintenance request submitted by a user
/// </summary>
public class MaintenanceRequest : BaseEntity
{
    [ForeignKey("User")]
    public int UserId { get; set; }
    
    public virtual User? User { get; set; }
    
    [Required]
    [MaxLength(100)]
    public string Category { get; set; } = RequestCategory.General;
    
    [Required]
    [MaxLength(500)]
    public string Title { get; set; } = string.Empty;
    
    [Required]
    [Column(TypeName = "TEXT")]
    public string Description { get; set; } = string.Empty;
    
    [Required]
    [MaxLength(20)]
    public string Priority { get; set; } = RequestPriority.Medium;
    
    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = RequestStatus.Pending;
    
    [MaxLength(255)]
    public string? Location { get; set; }
    
    [MaxLength(500)]
    public string? ImageUrl { get; set; }
    
    [MaxLength(1000)]
    public string? Notes { get; set; }
    
    public DateTime? ScheduledDate { get; set; }
    
    public DateTime? CompletedAt { get; set; }
    
    [ForeignKey("AssignedToUser")]
    public int? AssignedToUserId { get; set; }
    
    public virtual User? AssignedToUser { get; set; }
    
    public DateTime? FirstResponseAt { get; set; }
    
    public DateTime? InProgressAt { get; set; }
    
    public int? Rating { get; set; } // 1-5 rating after completion
    
    [MaxLength(1000)]
    public string? Feedback { get; set; }

    public int TenantId { get; set; }
    public Tenant? Tenant { get; set; }

}

/// <summary>
/// Request category constants
/// </summary>
public static class RequestCategory
{
    public const string Electrical = "Electrical";
    public const string Plumbing = "Plumbing";
    public const string HVAC = "HVAC";
    public const string General = "General";
    public const string Structural = "Structural";
    public const string Cleaning = "Cleaning";
    public const string Security = "Security";
    public const string Landscaping = "Landscaping";
    public const string Other = "Other";
}

/// <summary>
/// Request priority constants
/// </summary>
public static class RequestPriority
{
    public const string Low = "Low";
    public const string Medium = "Medium";
    public const string High = "High";
    public const string Critical = "Critical";
}

/// <summary>
/// Request status constants
/// </summary>
public static class RequestStatus
{
    public const string Pending = "Pending";
    public const string InProgress = "InProgress";
    public const string OnHold = "OnHold";
    public const string Completed = "Completed";
    public const string Cancelled = "Cancelled";
    public const string Rejected = "Rejected";
}

/// <summary>
/// Extension methods for MaintenanceRequest
/// </summary>
public static class MaintenanceRequestExtensions
{
    public static bool CanBeCancelled(this MaintenanceRequest request)
    {
        return request.Status == RequestStatus.Pending || 
               request.Status == RequestStatus.InProgress;
    }
    
    public static bool IsCompleted(this MaintenanceRequest request)
    {
        return request.Status == RequestStatus.Completed;
    }
    
    public static bool IsActive(this MaintenanceRequest request)
    {
        return request.Status == RequestStatus.Pending || 
               request.Status == RequestStatus.InProgress;
    }
    
    public static void MarkAsInProgress(this MaintenanceRequest request)
    {
        request.Status = RequestStatus.InProgress;
        request.InProgressAt ??= DateTime.UtcNow;
        request.FirstResponseAt ??= DateTime.UtcNow;
    }
    
    public static void MarkAsCompleted(this MaintenanceRequest request)
    {
        request.Status = RequestStatus.Completed;
        request.CompletedAt = DateTime.UtcNow;
    }
    
    public static TimeSpan? GetResolutionTime(this MaintenanceRequest request)
    {
        if (request.CreatedAt == default || request.CompletedAt == null)
            return null;
        
        return request.CompletedAt - request.CreatedAt;
    }
    public static bool InventoryDeducted { get; set; }
    public static DateTime? InventoryDeductedAt { get; set; }

}

