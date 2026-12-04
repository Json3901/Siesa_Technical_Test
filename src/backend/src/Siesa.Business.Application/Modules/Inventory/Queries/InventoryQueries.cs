using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Application.Common;
using Siesa.Business.Application.Common.Exceptions;
using Siesa.Business.Domain.Inventory;

namespace Siesa.Business.Application.Modules.Inventory.Queries;

/// <summary>Stock balance of a product as stored (RN-02: it always equals the last ledger balance).</summary>
public sealed record InventoryStockRow(
    long ProductId, string Sku, string Name, bool IsActive, int CurrentStock, decimal AverageCost, int MinStockThreshold);

/// <summary>Row of the inventory panel (HU-03).</summary>
public sealed record InventoryItemDto(
    long ProductId,
    string Sku,
    string Name,
    bool IsActive,
    int CurrentStock,
    decimal AverageCost,
    decimal InventoryValue,
    int MinStockThreshold,
    bool LowStock);

/// <summary>Document that originated a ledger movement.</summary>
public enum StockReferenceType
{
    Purchase,
    Sale,
    InventoryAdjustment,
}

/// <summary>Stock Ledger entry with its source document (HU-04).</summary>
public sealed record StockMovementDto(
    long Id,
    StockMovementType MovementType,
    int Quantity,
    decimal UnitCost,
    int BalanceAfter,
    decimal AverageCostAfter,
    StockReferenceType ReferenceType,
    long ReferenceId,
    string ReferenceNumber,
    DateTimeOffset CreatedAt);

public interface IInventoryReadService
{
    /// <summary>Products with their balance, filtered by SKU/name text, ordered by SKU.</summary>
    Task<IReadOnlyList<InventoryStockRow>> SearchAsync(string? search, CancellationToken cancellationToken = default);

    /// <summary>Ledger of a product in chronological order, or null when the product does not exist.</summary>
    Task<IReadOnlyList<StockMovement>?> GetMovementsAsync(long productId, CancellationToken cancellationToken = default);
}

/// <summary>Inventory panel with valuation and low-stock flag (HU-03).</summary>
public sealed record GetInventoryQuery(string? Search, bool LowStockOnly) : IQuery<IReadOnlyList<InventoryItemDto>>;

public sealed class GetInventoryHandler(IInventoryReadService readService) : IQueryHandler<GetInventoryQuery, IReadOnlyList<InventoryItemDto>>
{
    public async Task<IReadOnlyList<InventoryItemDto>> HandleAsync(GetInventoryQuery request, CancellationToken cancellationToken)
    {
        var rows = await readService.SearchAsync(request.Search?.Trim(), cancellationToken);
        return rows
            .Select(row => new InventoryItemDto(
                row.ProductId,
                row.Sku,
                row.Name,
                row.IsActive,
                row.CurrentStock,
                row.AverageCost,
                Money.RoundAmount(row.CurrentStock * row.AverageCost),
                row.MinStockThreshold,
                IsLowStock(row.CurrentStock, row.MinStockThreshold)))
            .Where(item => !request.LowStockOnly || item.LowStock)
            .ToList();
    }

    /// <summary>A product is low on stock when its balance reaches its minimum threshold.</summary>
    public static bool IsLowStock(int currentStock, int minStockThreshold) => currentStock <= minStockThreshold;
}

/// <summary>Stock Ledger of one product (HU-04).</summary>
public sealed record GetStockMovementsQuery(long ProductId) : IQuery<IReadOnlyList<StockMovementDto>>;

public sealed class GetStockMovementsHandler(IInventoryReadService readService)
    : IQueryHandler<GetStockMovementsQuery, IReadOnlyList<StockMovementDto>>
{
    public async Task<IReadOnlyList<StockMovementDto>> HandleAsync(GetStockMovementsQuery request, CancellationToken cancellationToken)
    {
        var movements = await readService.GetMovementsAsync(request.ProductId, cancellationToken)
            ?? throw new NotFoundException("Product", request.ProductId);
        return movements.Select(ToDto).ToList();
    }

    public static StockMovementDto ToDto(StockMovement movement)
    {
        var (type, id, number) = movement switch
        {
            { PurchaseId: long purchaseId } => (StockReferenceType.Purchase, purchaseId, DocumentNumbers.Purchase(purchaseId)),
            { SaleId: long saleId } => (StockReferenceType.Sale, saleId, DocumentNumbers.Sale(saleId)),
            { InventoryAdjustmentId: long adjustmentId } => (StockReferenceType.InventoryAdjustment, adjustmentId, DocumentNumbers.Adjustment(adjustmentId)),
            _ => throw new InvalidOperationException($"Stock movement {movement.Id} has no source document."),
        };
        return new StockMovementDto(
            movement.Id, movement.MovementType, movement.Quantity, movement.UnitCost, movement.BalanceAfter,
            movement.AverageCostAfter, type, id, number, movement.CreatedAt);
    }
}
