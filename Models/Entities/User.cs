using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MaintenanceWebApi.Models.Entities;

/// <summary>
/// Represents a user in the maintenance system
/// </summary>
public class User : BaseEntity
{
    [Required]
    [MaxLength(100)]
    public string FullName { get; set; } = string.Empty;
    
    [Required]
    [MaxLength(255)]
    [Column(TypeName = "varchar(255)")]
    public string Email { get; set; } = string.Empty;
    
    [Required]
    [MaxLength(255)]
    public string PasswordHash { get; set; } = string.Empty;
    
    [Required]
    [MaxLength(20)]
    public string Role { get; set; } = UserRole.User;
    
    [MaxLength(20)]
    public string? PhoneNumber { get; set; }
    
    [MaxLength(500)]
    public string? Address { get; set; }
    
    public DateTime? LastLoginAt { get; set; }
    
    public int FailedLoginAttempts { get; set; } = 0;
    
    public DateTime? LockoutEnd { get; set; }
    
    // Navigation property
    public virtual ICollection<MaintenanceRequest> MaintenanceRequests { get; set; } = new List<MaintenanceRequest>();

    public int TenantId { get; set; }
    public Tenant? Tenant { get; set; }

}

/// <summary>
/// User role constants
/// </summary>
public static class UserRole
{
    public const string User = "User";
    public const string Admin = "Admin";
    public const string Staff = "Staff";
    public const string SuperAdmin = "SuperAdmin";
}

/// <summary>
/// Extension method to check if user is locked out
/// </summary>
public static class UserExtensions
{
    public static bool IsLockedOut(this User user)
    {
        return user.LockoutEnd.HasValue && user.LockoutEnd.Value > DateTime.UtcNow;
    }
    
    public static void LockOut(this User user, TimeSpan duration)
    {
        user.LockoutEnd = DateTime.UtcNow.Add(duration);
        user.FailedLoginAttempts++;
    }
    
    public static void ResetLockout(this User user)
    {
        user.LockoutEnd = null;
        user.FailedLoginAttempts = 0;
    }
}

