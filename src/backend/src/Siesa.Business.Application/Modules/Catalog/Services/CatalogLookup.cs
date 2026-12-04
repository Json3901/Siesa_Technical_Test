using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Application.Common.Exceptions;
using Siesa.Business.Application.Modules.Catalog.Contracts;
using Siesa.Business.Application.Modules.Catalog.Products;
using Siesa.Business.Domain.Catalog;

namespace Siesa.Business.Application.Modules.Catalog.Services;

public sealed class CatalogLookup(
    IProductRepository products,
    IRepository<Supplier> suppliers,
    IRepository<Customer> customers) : ICatalogLookup
{
    public async Task<IReadOnlyDictionary<long, ProductSnapshot>> GetActiveProductsAsync(
        IReadOnlyCollection<long> productIds, CancellationToken cancellationToken = default)
    {
        var found = await products.GetByIdsAsync(productIds, cancellationToken);

        var missing = productIds.FirstOrDefault(id => found.All(product => product.Id != id), -1);
        if (missing != -1)
        {
            throw new NotFoundException("Product", missing);
        }

        var inactive = found.FirstOrDefault(product => !product.IsActive);
        if (inactive is not null)
        {
            throw new BusinessRuleException("Inactive product", $"Product '{inactive.Sku}' is inactive and cannot be used in new transactions.");
        }

        return found.ToDictionary(product => product.Id, product => new ProductSnapshot(product.Id, product.Sku, product.Name, product.SalePrice));
    }

    public async Task<IReadOnlyDictionary<long, string>> GetSkusAsync(IReadOnlyCollection<long> productIds, CancellationToken cancellationToken = default)
        => (await products.GetByIdsAsync(productIds, cancellationToken)).ToDictionary(product => product.Id, product => product.Sku);

    public Task EnsureActiveSupplierAsync(long supplierId, CancellationToken cancellationToken = default)
        => EnsureActiveAsync(suppliers, supplierId, cancellationToken);

    public Task EnsureActiveCustomerAsync(long customerId, CancellationToken cancellationToken = default)
        => EnsureActiveAsync(customers, customerId, cancellationToken);

    private static async Task EnsureActiveAsync<TPartner>(IRepository<TPartner> partners, long id, CancellationToken cancellationToken)
        where TPartner : BusinessPartner
    {
        var partner = await partners.GetByIdAsync(id, cancellationToken) ?? throw new NotFoundException(typeof(TPartner).Name, id);
        if (!partner.IsActive)
        {
            throw new BusinessRuleException(
                $"Inactive {typeof(TPartner).Name.ToLowerInvariant()}",
                $"{typeof(TPartner).Name} '{partner.Name}' is inactive and cannot be used in new transactions.");
        }
    }
}
