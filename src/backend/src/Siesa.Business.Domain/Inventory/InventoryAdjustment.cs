using Siesa.Business.Domain.Common;

namespace Siesa.Business.Domain.Inventory;

/// <summary>Direction of a manual adjustment.</summary>
public enum AdjustmentType
{
    In,
    Out,
}

/// <summary>
/// Manual stock correction with its mandatory reason (HU-05). Immutable once recorded:
/// its effect lives in the Stock Ledger movement that references it.
/// </summary>
public sealed class InventoryAdjustment : Entity
{
    public long ProductId { get; set; }

    public AdjustmentType Type { get; set; }

    public int Quantity { get; set; }

    /// <summary>Entry cost for <c>In</c>; the average cost at that moment for <c>Out</c> (RN-12).</summary>
    public decimal UnitCost { get; set; }

    public string Reason { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }
}
