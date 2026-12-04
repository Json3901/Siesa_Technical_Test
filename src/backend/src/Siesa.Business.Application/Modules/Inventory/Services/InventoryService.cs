using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Application.Modules.Inventory.Contracts;
using Siesa.Business.Domain.Inventory;

namespace Siesa.Business.Application.Modules.Inventory.Services;

public sealed class InventoryService(IRepository<ProductStock> stocks, TimeProvider clock) : IInventoryService
{
    public Task InitializeStockAsync(long productId, CancellationToken cancellationToken = default)
        => stocks.AddAsync(
            new ProductStock { Id = productId, CurrentStock = 0, AverageCost = 0m, UpdatedAt = clock.GetUtcNow() },
            cancellationToken);
}
