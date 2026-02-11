using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MaintenanceWebApi.Models.Entities;

/// <summary>
/// Represents a notification sent to users via different channels
/// </summary>
public class Notification : BaseEntity
{
    [ForeignKey("MaintenanceRequest")]
    public int? MaintenanceRequestId { get; set; }
    
    public virtual MaintenanceRequest? MaintenanceRequest { get; set; }
    
    [ForeignKey("User")]
    public int? UserId { get; set; }
    
    public virtual User? User { get; set; }
    
    [Required]
    [MaxLength(50)]
    public string Channel { get; set; } = NotificationChannel.Telegram;
    
    [Required]
    [MaxLength(255)]
    public string Subject { get; set; } = string.Empty;
    
    [Required]
    [Column(TypeName = "TEXT")]
    public string Message { get; set; } = string.Empty;
    
    [Required]
    [MaxLength(20)]
    public string Status { get; set; } = NotificationStatus.Pending;
    
    [MaxLength(500)]
    public string? Recipient { get; set; } // Email address, Telegram chat ID, etc.
    
    [MaxLength(1000)]
    public string? ErrorMessage { get; set; }
    
    public int RetryCount { get; set; } = 0;
    
    public DateTime? SentAt { get; set; }
    
    public DateTime? ReadAt { get; set; }
    
    [MaxLength(100)]
    public string? ExternalId { get; set; } // Telegram message ID, email message ID, etc.

    public int TenantId { get; set; }
    public Tenant? Tenant { get; set; }

}

/// <summary>
/// Notification channel constants
/// </summary>
public static class NotificationChannel
{
    public const string Telegram = "Telegram";
    public const string Email = "Email";
    public const string SMS = "SMS";
    public const string Push = "Push";
    public const string Webhook = "Webhook";
}

/// <summary>
/// Notification status constants
/// </summary>
public static class NotificationStatus
{
    public const string Pending = "Pending";
    public const string Queued = "Queued";
    public const string Sent = "Sent";
    public const string Delivered = "Delivered";
    public const string Failed = "Failed";
    public const string Cancelled = "Cancelled";
}

/// <summary>
/// Extension methods for Notification
/// </summary>
public static class NotificationExtensions
{
    public static void MarkAsSent(this Notification notification, string? externalId = null)
    {
        notification.Status = NotificationStatus.Sent;
        notification.SentAt = DateTime.UtcNow;
        notification.ExternalId = externalId;
        notification.RetryCount = 0;
    }
    
    public static void MarkAsFailed(this Notification notification, string errorMessage)
    {
        notification.Status = NotificationStatus.Failed;
        notification.ErrorMessage = errorMessage;
        notification.RetryCount++;
    }
    
    public static bool CanRetry(this Notification notification)
    {
        return notification.RetryCount < 3;
    }
    
    public static void MarkAsDelivered(this Notification notification)
    {
        notification.Status = NotificationStatus.Delivered;
        notification.ReadAt = DateTime.UtcNow;
    }
}

