using Microsoft.EntityFrameworkCore;
using Siesa.Business.Application.Modules.Inventory.Queries;
using Siesa.Business.Domain.Catalog;
using Siesa.Business.Domain.Inventory;

namespace Siesa.Business.Infrastructure.Persistence.ReadServices;

/// <summary>
/// Inventory panel and Stock Ledger queries. Reads product names from the catalog schema
/// (documented read-only exception, design.md §4.2).
/// </summary>
public sealed class InventoryReadService(BusinessDbContext context) : IInventoryReadService
{
    public async Task<IReadOnlyList<InventoryStockRow>> SearchAsync(string? search, CancellationToken cancellationToken = default)
    {
        var products = context.Set<Product>().AsNoTracking();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search}%";
            products = products.Where(product => EF.Functions.ILike(product.Sku, pattern) || EF.Functions.ILike(product.Name, pattern));
        }

        return await (
            from product in products
            join stock in context.Set<ProductStock>().AsNoTracking() on product.Id equals stock.Id into stocks
            from stock in stocks.DefaultIfEmpty()
            orderby product.Sku
            select new InventoryStockRow(
                product.Id,
                product.Sku,
                product.Name,
                product.IsActive,
                stock == null ? 0 : stock.CurrentStock,
                stock == null ? 0m : stock.AverageCost,
                product.MinStockThreshold))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StockMovement>?> GetMovementsAsync(long productId, CancellationToken cancellationToken = default)
    {
        if (!await context.Set<Product>().AnyAsync(product => product.Id == productId, cancellationToken))
        {
            return null;
        }

        return await context.Set<StockMovement>()
            .AsNoTracking()
            .Where(movement => movement.ProductId == productId)
            .OrderBy(movement => movement.Id)
            .ToListAsync(cancellationToken);
    }
}
