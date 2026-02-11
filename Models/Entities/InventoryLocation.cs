using System.ComponentModel.DataAnnotations;

namespace MaintenanceWebApi.Models.Entities;

public class InventoryLocation
{
    public int Id { get; set; }

    public int TenantId { get; set; }

    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = default!;

    [MaxLength(50)]
    public string? Code { get; set; }

    [MaxLength(255)]
    public string? Address { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public ICollection<InventoryStock> Stocks { get; set; } = new List<InventoryStock>();
    public ICollection<InventoryMovement> FromMovements { get; set; } = new List<InventoryMovement>();
    public ICollection<InventoryMovement> ToMovements { get; set; } = new List<InventoryMovement>();
}
