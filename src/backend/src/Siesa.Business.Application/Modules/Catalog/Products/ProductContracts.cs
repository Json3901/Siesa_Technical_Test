using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Domain.Catalog;

namespace Siesa.Business.Application.Modules.Catalog.Products;

/// <summary>Product as exposed by the API, including its read-only stock and average cost.</summary>
public sealed record ProductDto(
    long Id,
    string Sku,
    string Name,
    decimal SalePrice,
    int MinStockThreshold,
    bool IsActive,
    int CurrentStock,
    decimal AverageCost,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

/// <summary>Write-side repository of products.</summary>
public interface IProductRepository : IRepository<Product>
{
    Task<bool> ExistsBySkuAsync(string normalizedSku, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Product>> GetByIdsAsync(IReadOnlyCollection<long> ids, CancellationToken cancellationToken = default);
}

/// <summary>Read-side projections of products (CQRS queries).</summary>
public interface IProductReadService
{
    Task<ProductDto?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProductDto>> SearchAsync(string? search, bool? isActive, CancellationToken cancellationToken = default);
}

public static class ProductRules
{
    public const int SkuMaxLength = 50;
    public const int NameMaxLength = 200;

    /// <summary>RN-01: SKUs are compared ignoring case and surrounding spaces.</summary>
    public static string NormalizeSku(string sku) => sku.Trim().ToUpperInvariant();
}
