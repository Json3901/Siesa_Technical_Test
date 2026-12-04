using Siesa.Business.Domain.Common;

namespace Siesa.Business.Domain.Inventory;

/// <summary>
/// Materialized stock balance of a product (1:1). <see cref="Entity.Id"/> is the product id.
/// Only the inventory service changes it, always together with a stock movement (RN-02).
/// </summary>
public sealed class ProductStock : Entity
{
    public int CurrentStock { get; set; }

    public decimal AverageCost { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
