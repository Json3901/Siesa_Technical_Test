namespace Siesa.Business.Application.Modules.Catalog.Contracts;

/// <summary>Catalog data other modules need to register a document.</summary>
public sealed record ProductSnapshot(long Id, string Sku, string Name, decimal SalePrice);

/// <summary>
/// Public contract of the Catalog module. Purchases, sales and adjustments use it to check that
/// products and partners exist (404) and are active (422, RN-10) before moving stock.
/// </summary>
public interface ICatalogLookup
{
    /// <summary>Returns every requested product, or throws if any is missing or inactive.</summary>
    Task<IReadOnlyDictionary<long, ProductSnapshot>> GetActiveProductsAsync(
        IReadOnlyCollection<long> productIds, CancellationToken cancellationToken = default);

    /// <summary>SKU of each existing product, active or not (used to label messages of past documents).</summary>
    Task<IReadOnlyDictionary<long, string>> GetSkusAsync(IReadOnlyCollection<long> productIds, CancellationToken cancellationToken = default);

    Task EnsureActiveSupplierAsync(long supplierId, CancellationToken cancellationToken = default);

    Task EnsureActiveCustomerAsync(long customerId, CancellationToken cancellationToken = default);
}
