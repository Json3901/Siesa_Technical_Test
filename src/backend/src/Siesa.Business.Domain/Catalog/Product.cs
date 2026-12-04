using Siesa.Business.Domain.Common;

namespace Siesa.Business.Domain.Catalog;

/// <summary>
/// Catalog item that is purchased and sold. Stock and cost live in the Inventory module (ProductStock).
/// </summary>
public sealed class Product : Entity
{
    /// <summary>Normalized SKU (trimmed, upper case). Unique and immutable (RN-01).</summary>
    public string Sku { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public decimal SalePrice { get; set; }

    public int MinStockThreshold { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
