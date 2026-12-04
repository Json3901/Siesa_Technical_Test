using Microsoft.EntityFrameworkCore;
using Siesa.Business.Application.Modules.Catalog.Products;
using Siesa.Business.Domain.Catalog;
using Siesa.Business.Domain.Inventory;

namespace Siesa.Business.Infrastructure.Persistence.ReadServices;

public sealed class ProductReadService(BusinessDbContext context) : IProductReadService
{
    public Task<ProductDto?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        => Project(context.Set<Product>().Where(product => product.Id == id)).FirstOrDefaultAsync(cancellationToken);

    public async Task<IReadOnlyList<ProductDto>> SearchAsync(string? search, bool? isActive, CancellationToken cancellationToken = default)
    {
        var query = context.Set<Product>().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(product => EF.Functions.ILike(product.Sku, pattern) || EF.Functions.ILike(product.Name, pattern));
        }

        if (isActive is not null)
        {
            query = query.Where(product => product.IsActive == isActive);
        }

        return await Project(query.OrderBy(product => product.Sku)).ToListAsync(cancellationToken);
    }

    private IQueryable<ProductDto> Project(IQueryable<Product> products)
        => from product in products.AsNoTracking()
           join stock in context.Set<ProductStock>().AsNoTracking() on product.Id equals stock.Id into stocks
           from stock in stocks.DefaultIfEmpty()
           select new ProductDto(
               product.Id,
               product.Sku,
               product.Name,
               product.SalePrice,
               product.MinStockThreshold,
               product.IsActive,
               stock == null ? 0 : stock.CurrentStock,
               stock == null ? 0m : stock.AverageCost,
               product.CreatedAt,
               product.UpdatedAt);
}
