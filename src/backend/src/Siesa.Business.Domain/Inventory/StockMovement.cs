using Siesa.Business.Domain.Common;

namespace Siesa.Business.Domain.Inventory;

/// <summary>Closed set of Stock Ledger movement types (RN-11).</summary>
public enum StockMovementType
{
    PurchaseIn,
    PurchaseCancelOut,
    SaleOut,
    SaleCancelIn,
    AdjustmentIn,
    AdjustmentOut,
}

/// <summary>
/// Immutable Stock Ledger entry (RN-02, RN-07). Exactly one source document is set:
/// a purchase, a sale or an inventory adjustment (enforced by a CHECK constraint).
/// </summary>
public sealed class StockMovement : Entity
{
    public long ProductId { get; set; }

    public StockMovementType MovementType { get; set; }

    public int Quantity { get; set; }

    public decimal UnitCost { get; set; }

    public int BalanceAfter { get; set; }

    public decimal AverageCostAfter { get; set; }

    public long? PurchaseId { get; set; }

    public long? SaleId { get; set; }

    public long? InventoryAdjustmentId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
