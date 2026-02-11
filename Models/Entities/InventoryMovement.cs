using System.ComponentModel.DataAnnotations;

namespace MaintenanceWebApi.Models.Entities;

public class InventoryMovement
{
    public int Id { get; set; }

    public int TenantId { get; set; }

    public int InventoryItemId { get; set; }

    public int? FromLocationId { get; set; }
    public int? ToLocationId { get; set; }

    public InventoryMovementType Type { get; set; }

    public decimal Quantity { get; set; }

    public decimal? UnitCost { get; set; }

    [MaxLength(100)]
    public string? Reference { get; set; }

    [MaxLength(500)]
    public string? Note { get; set; }

    public int CreatedByUserId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public InventoryItem InventoryItem { get; set; } = default!;
    public InventoryLocation? FromLocation { get; set; }
    public InventoryLocation? ToLocation { get; set; }
}
