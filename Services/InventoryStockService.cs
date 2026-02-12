using MaintenanceWebApi.Data;
using MaintenanceWebApi.Models.Entities;
using Microsoft.EntityFrameworkCore;

public interface IInventoryStockService
{
    Task<(bool ok, string? error)> ApplyMovementAsync(InventoryMovement movement);
}

public class InventoryStockService : IInventoryStockService
{
    private readonly ApplicationDbContext _db;

    public InventoryStockService(ApplicationDbContext db) => _db = db;

    public async Task<(bool ok, string? error)> ApplyMovementAsync(InventoryMovement m)
    {
        if (m.Quantity <= 0) return (false, "Quantity must be greater than 0.");

        // Basic validations for movement types
        if (m.Type == InventoryMovementType.Transfer)
        {
            if (m.FromLocationId == null || m.ToLocationId == null)
                return (false, "Transfer requires From and To locations.");
            if (m.FromLocationId == m.ToLocationId)
                return (false, "From and To locations cannot be the same.");
        }

        if (m.Type == InventoryMovementType.Issue)
        {
            if (m.FromLocationId == null)
                return (false, "Issue requires a From location.");
        }

        if (m.Type == InventoryMovementType.Purchase)
        {
            if (m.ToLocationId == null)
                return (false, "Purchase requires a To location.");
        }

        using var tx = await _db.Database.BeginTransactionAsync();

        // 1) Deduct from source (if applicable)
        if (m.FromLocationId.HasValue)
        {
            var fromStock = await GetOrCreateStockRowAsync(m.InventoryItemId, m.FromLocationId.Value);

            if (fromStock.QuantityOnHand < m.Quantity)
                return (false, "Insufficient stock at source location.");

            fromStock.QuantityOnHand -= m.Quantity;
            fromStock.UpdatedAt = DateTime.UtcNow;
        }

        // 2) Add to destination (if applicable)
        if (m.ToLocationId.HasValue)
        {
            var toStock = await GetOrCreateStockRowAsync(m.InventoryItemId, m.ToLocationId.Value);

            toStock.QuantityOnHand += m.Quantity;
            toStock.UpdatedAt = DateTime.UtcNow;
        }

        // 3) Record movement (audit trail)
        m.TenantId = _db.TenantId;
        m.CreatedAt = DateTime.UtcNow;
        _db.InventoryMovements.Add(m);

        await _db.SaveChangesAsync();
        await tx.CommitAsync();

        return (true, null);

        
    }

    private async Task<InventoryStock> GetOrCreateStockRowAsync(int itemId, int locationId)
    {
        var stock = await _db.InventoryStocks
            .FirstOrDefaultAsync(x => x.InventoryItemId == itemId && x.InventoryLocationId == locationId);

        if (stock != null) return stock;

        stock = new InventoryStock
        {
            TenantId = _db.TenantId,
            InventoryItemId = itemId,
            InventoryLocationId = locationId,
            QuantityOnHand = 0,
            UpdatedAt = DateTime.UtcNow
        };

        _db.InventoryStocks.Add(stock);
        // Don’t SaveChanges here (keep in same transaction)
        return stock;
    }
}
