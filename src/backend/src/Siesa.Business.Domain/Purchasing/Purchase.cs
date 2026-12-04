using Siesa.Business.Domain.Common;

namespace Siesa.Business.Domain.Purchasing;

/// <summary>Purchase document. Confirmed on creation; it can only be cancelled afterwards (RN-07).</summary>
public sealed class Purchase : Entity
{
    public long SupplierId { get; set; }

    public DocumentStatus Status { get; set; } = DocumentStatus.Confirmed;

    public decimal TotalAmount { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? CancelledAt { get; set; }

    public string? CancellationReason { get; set; }

    public List<PurchaseLine> Lines { get; set; } = [];
}

public sealed class PurchaseLine : Entity
{
    public long PurchaseId { get; set; }

    public long ProductId { get; set; }

    public int Quantity { get; set; }

    public decimal UnitCost { get; set; }

    public decimal LineTotal { get; set; }
}
