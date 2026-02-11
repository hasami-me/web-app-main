using System.ComponentModel.DataAnnotations;

namespace MaintenanceWebApi.Models.Entities;

public class InventoryItem
{
    public int Id { get; set; }

    public int TenantId { get; set; }

    [Required]
    [MaxLength(150)]
    public string Name { get; set; } = default!;

    [MaxLength(50)]
    public string? Sku { get; set; }

    [MaxLength(100)]
    public string? Category { get; set; }

    [Required]
    [MaxLength(20)]
    public string Unit { get; set; } = "pcs";

    public decimal ReorderLevel { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public ICollection<InventoryStock> Stocks { get; set; } = new List<InventoryStock>();
    public ICollection<InventoryMovement> Movements { get; set; } = new List<InventoryMovement>();
}
