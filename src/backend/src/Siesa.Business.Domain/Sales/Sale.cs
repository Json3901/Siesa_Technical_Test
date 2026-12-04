using Siesa.Business.Domain.Common;

namespace Siesa.Business.Domain.Sales;

/// <summary>Sale document. Confirmed on creation; it can only be cancelled afterwards (RN-07).</summary>
public sealed class Sale : Entity
{
    public long CustomerId { get; set; }

    public DocumentStatus Status { get; set; } = DocumentStatus.Confirmed;

    public decimal TotalAmount { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? CancelledAt { get; set; }

    public string? CancellationReason { get; set; }

    public List<SaleLine> Lines { get; set; } = [];
}

/// <summary>Sale line with the price and cost frozen at the moment of the sale (RN-06).</summary>
public sealed class SaleLine : Entity
{
    public long SaleId { get; set; }

    public long ProductId { get; set; }

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal UnitCostSnapshot { get; set; }

    public decimal LineTotal { get; set; }
}
