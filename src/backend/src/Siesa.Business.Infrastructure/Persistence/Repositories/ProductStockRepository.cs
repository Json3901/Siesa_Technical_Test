using Microsoft.EntityFrameworkCore;
using Siesa.Business.Application.Modules.Inventory.Services;
using Siesa.Business.Domain.Inventory;

namespace Siesa.Business.Infrastructure.Persistence.Repositories;

public sealed class ProductStockRepository(BusinessDbContext context) : Repository<ProductStock>(context), IProductStockRepository
{
    /// <summary>
    /// RN-08: row locks taken in product id order. A concurrent transaction asking for the same rows waits here
    /// until the first one commits, and then reads the updated balance.
    /// </summary>
    public async Task<IReadOnlyList<ProductStock>> GetForUpdateAsync(IReadOnlyCollection<long> productIds, CancellationToken cancellationToken = default)
    {
        var ids = productIds.Distinct().ToArray();
        return await Set
            .FromSql($"SELECT * FROM inventory.product_stocks WHERE product_id = ANY({ids}) ORDER BY product_id FOR UPDATE")
            .ToListAsync(cancellationToken);
    }
}
