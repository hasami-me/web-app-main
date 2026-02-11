using System.ComponentModel.DataAnnotations;

namespace MaintenanceWebApi.Models.Entities;

public class RequestPartUsage
{
    public int Id { get; set; }

    public int TenantId { get; set; }

    public int MaintenanceRequestId { get; set; }
    public MaintenanceRequest? MaintenanceRequest { get; set; }

    public int InventoryItemId { get; set; }
    public InventoryItem? InventoryItem { get; set; }

    public int InventoryLocationId { get; set; }
    public InventoryLocation? InventoryLocation { get; set; }

    public decimal Quantity { get; set; }

    [MaxLength(500)]
    public string? Note { get; set; }

    public int CreatedByUserId { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
