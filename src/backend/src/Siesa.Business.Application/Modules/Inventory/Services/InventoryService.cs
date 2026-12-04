using System.Globalization;
using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Application.Common;
using Siesa.Business.Application.Common.Exceptions;
using Siesa.Business.Application.Modules.Inventory.Contracts;
using Siesa.Business.Domain.Inventory;

namespace Siesa.Business.Application.Modules.Inventory.Services;

/// <summary>Repository of stock balances with the pessimistic lock required by RN-08.</summary>
public interface IProductStockRepository : IRepository<ProductStock>
{
    /// <summary>
    /// Loads and locks the balances (<c>SELECT ... FOR UPDATE</c>) ordered by product id, so concurrent
    /// transactions always lock in the same order and cannot deadlock.
    /// </summary>
    Task<IReadOnlyList<ProductStock>> GetForUpdateAsync(IReadOnlyCollection<long> productIds, CancellationToken cancellationToken = default);
}

public sealed class InventoryService(
    IProductStockRepository stocks,
    IRepository<StockMovement> movements,
    TimeProvider clock) : IInventoryService
{
    private static readonly StockMovementType[] EntryTypes =
        [StockMovementType.PurchaseIn, StockMovementType.SaleCancelIn, StockMovementType.AdjustmentIn];

    public Task InitializeStockAsync(long productId, CancellationToken cancellationToken = default)
        => stocks.AddAsync(
            new ProductStock { Id = productId, CurrentStock = 0, AverageCost = 0m, UpdatedAt = clock.GetUtcNow() },
            cancellationToken);

    public async Task<IReadOnlyList<StockMovementResult>> ReceiveAsync(
        StockMovementType type, StockSource source, IReadOnlyCollection<StockReceipt> receipts, CancellationToken cancellationToken = default)
    {
        if (!EntryTypes.Contains(type))
        {
            throw new ArgumentException($"{type} is not an entry movement.", nameof(type));
        }

        var balances = await LockAsync(receipts.Select(receipt => receipt.ProductId).ToList(), cancellationToken);
        var now = clock.GetUtcNow();
        var results = new List<StockMovementResult>();

        foreach (var receipt in receipts)
        {
            var stock = balances[receipt.ProductId];
            stock.AverageCost = WeightedAverageCostCalculator.Calculate(stock.CurrentStock, stock.AverageCost, receipt.Quantity, receipt.UnitCost);
            stock.CurrentStock += receipt.Quantity;
            results.Add(await RecordAsync(stock, type, source, receipt.Quantity, Money.RoundCost(receipt.UnitCost), now, cancellationToken));
        }

        return results;
    }

    public async Task<IReadOnlyList<StockMovementResult>> IssueAsync(
        StockMovementType type, StockSource source, IReadOnlyCollection<StockIssue> issues, CancellationToken cancellationToken = default)
    {
        if (EntryTypes.Contains(type))
        {
            throw new ArgumentException($"{type} is not an exit movement.", nameof(type));
        }

        var balances = await LockAsync(issues.Select(issue => issue.ProductId).ToList(), cancellationToken);
        var shortages = issues
            .Where(issue => balances[issue.ProductId].CurrentStock < issue.Quantity)
            .Select(issue => $"product '{issue.Label ?? issue.ProductId.ToString(CultureInfo.InvariantCulture)}' (available {balances[issue.ProductId].CurrentStock}, requested {issue.Quantity})")
            .ToList();
        if (shortages.Count > 0)
        {
            throw new ConflictException("Insufficient stock", $"Insufficient stock for {string.Join("; ", shortages)}.");
        }

        var now = clock.GetUtcNow();
        var results = new List<StockMovementResult>();
        foreach (var issue in issues)
        {
            var stock = balances[issue.ProductId];
            stock.CurrentStock -= issue.Quantity; // RN-12: exits never change the average cost
            var unitCost = Money.RoundCost(issue.UnitCost ?? stock.AverageCost);
            results.Add(await RecordAsync(stock, type, source, issue.Quantity, unitCost, now, cancellationToken));
        }

        return results;
    }

    private async Task<Dictionary<long, ProductStock>> LockAsync(List<long> productIds, CancellationToken cancellationToken)
    {
        var locked = await stocks.GetForUpdateAsync(productIds, cancellationToken);
        var missing = productIds.FirstOrDefault(id => locked.All(stock => stock.Id != id), -1);
        if (missing != -1)
        {
            throw new NotFoundException("Product stock", missing);
        }

        return locked.ToDictionary(stock => stock.Id);
    }

    private async Task<StockMovementResult> RecordAsync(
        ProductStock stock, StockMovementType type, StockSource source, int quantity, decimal unitCost, DateTimeOffset now, CancellationToken cancellationToken)
    {
        stock.UpdatedAt = now;
        stocks.Update(stock);
        await movements.AddAsync(new StockMovement
        {
            ProductId = stock.Id,
            MovementType = type,
            Quantity = quantity,
            UnitCost = unitCost,
            BalanceAfter = stock.CurrentStock,
            AverageCostAfter = stock.AverageCost,
            PurchaseId = source.PurchaseId,
            SaleId = source.SaleId,
            InventoryAdjustmentId = source.InventoryAdjustmentId,
            CreatedAt = now,
        }, cancellationToken);

        return new StockMovementResult(stock.Id, quantity, unitCost, stock.CurrentStock, stock.AverageCost);
    }
}

/// <summary>RN-05: moving weighted average cost, rounded to 4 decimals (away from zero).</summary>
public static class WeightedAverageCostCalculator
{
    public static decimal Calculate(int currentStock, decimal currentAverageCost, int incomingQuantity, decimal incomingUnitCost)
    {
        var totalQuantity = currentStock + incomingQuantity;
        if (totalQuantity <= 0)
        {
            return Money.RoundCost(currentAverageCost);
        }

        var totalValue = (currentStock * currentAverageCost) + (incomingQuantity * incomingUnitCost);
        return Money.RoundCost(totalValue / totalQuantity);
    }
}
