using Siesa.Business.Domain.Inventory;

namespace Siesa.Business.Application.Modules.Inventory.Contracts;

/// <summary>Document that originates stock movements. Exactly one id is set.</summary>
public sealed record StockSource(long? PurchaseId, long? SaleId, long? InventoryAdjustmentId)
{
    public static StockSource Purchase(long id) => new(id, null, null);

    public static StockSource Sale(long id) => new(null, id, null);

    public static StockSource Adjustment(long id) => new(null, null, id);
}

/// <summary>Units entering stock at a given unit cost.</summary>
public sealed record StockReceipt(long ProductId, int Quantity, decimal UnitCost);

/// <summary>
/// Units leaving stock. A null unit cost means "the current average cost" (RN-12).
/// The label (usually the SKU) names the product in the insufficient-stock message.
/// </summary>
public sealed record StockIssue(long ProductId, int Quantity, decimal? UnitCost = null, string? Label = null);

/// <summary>What the ledger recorded for one product.</summary>
public sealed record StockMovementResult(long ProductId, int Quantity, decimal UnitCost, int BalanceAfter, decimal AverageCostAfter);

/// <summary>
/// Public contract of the Inventory module. Other modules change stock only through it (RN-02).
/// Every call locks the affected balances with <c>SELECT ... FOR UPDATE</c> ordered by product id (RN-08)
/// and must run inside the command transaction (RN-04).
/// </summary>
public interface IInventoryService
{
    /// <summary>Creates the stock balance of a new product with zero stock and zero average cost.</summary>
    Task InitializeStockAsync(long productId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Entries (<c>PurchaseIn</c>, <c>SaleCancelIn</c>, <c>AdjustmentIn</c>): add stock and recalculate the
    /// weighted average cost (RN-05).
    /// </summary>
    Task<IReadOnlyList<StockMovementResult>> ReceiveAsync(
        StockMovementType type, StockSource source, IReadOnlyCollection<StockReceipt> receipts, CancellationToken cancellationToken = default);

    /// <summary>
    /// Exits (<c>SaleOut</c>, <c>PurchaseCancelOut</c>, <c>AdjustmentOut</c>): remove stock without changing the
    /// average cost (RN-12). Fails with a conflict when the stock is not enough (RN-03).
    /// </summary>
    Task<IReadOnlyList<StockMovementResult>> IssueAsync(
        StockMovementType type, StockSource source, IReadOnlyCollection<StockIssue> issues, CancellationToken cancellationToken = default);
}
