namespace MaintenanceWebApi.Models.Entities;

public class InventoryStock
{
    public int Id { get; set; }

    public int TenantId { get; set; }

    public int InventoryItemId { get; set; }
    public int InventoryLocationId { get; set; }

    public decimal QuantityOnHand { get; set; }

    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation
    public InventoryItem InventoryItem { get; set; } = default!;
    public InventoryLocation InventoryLocation { get; set; } = default!;
}
