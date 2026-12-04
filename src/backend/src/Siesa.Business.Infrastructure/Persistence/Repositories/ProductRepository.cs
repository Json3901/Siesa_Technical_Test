using Microsoft.EntityFrameworkCore;
using Siesa.Business.Application.Modules.Catalog.Products;
using Siesa.Business.Domain.Catalog;

namespace Siesa.Business.Infrastructure.Persistence.Repositories;

public sealed class ProductRepository(BusinessDbContext context) : Repository<Product>(context), IProductRepository
{
    public Task<bool> ExistsBySkuAsync(string normalizedSku, CancellationToken cancellationToken = default)
        => Set.AnyAsync(product => product.Sku == normalizedSku, cancellationToken);

    public async Task<IReadOnlyList<Product>> GetByIdsAsync(IReadOnlyCollection<long> ids, CancellationToken cancellationToken = default)
        => await Set.Where(product => ids.Contains(product.Id)).ToListAsync(cancellationToken);
}
