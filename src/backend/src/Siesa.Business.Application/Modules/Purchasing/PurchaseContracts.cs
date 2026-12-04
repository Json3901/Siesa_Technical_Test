using Siesa.Business.Domain.Common;

namespace Siesa.Business.Application.Modules.Purchasing;

public sealed record PurchaseLineDto(long ProductId, string Sku, string ProductName, int Quantity, decimal UnitCost, decimal LineTotal);

/// <summary>Purchase with its lines, as returned by the API (HU-06, HU-10).</summary>
public sealed record PurchaseDto(
    long Id,
    string Number,
    long SupplierId,
    string SupplierName,
    DocumentStatus Status,
    decimal TotalAmount,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CancelledAt,
    string? CancellationReason,
    IReadOnlyList<PurchaseLineDto> Lines);

/// <summary>Row of the purchases list (HU-10).</summary>
public sealed record PurchaseSummaryDto(
    long Id,
    string Number,
    long SupplierId,
    string SupplierName,
    DocumentStatus Status,
    decimal TotalAmount,
    int LineCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CancelledAt);

public interface IPurchaseReadService
{
    Task<PurchaseDto?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PurchaseSummaryDto>> SearchAsync(long? supplierId, DocumentStatus? status, CancellationToken cancellationToken = default);
}

public static class PurchaseNumbers
{
    /// <summary>Human-readable document number shown in the UI and the Stock Ledger (e.g. PUR-000004).</summary>
    public static string Format(long id) => Common.DocumentNumbers.Purchase(id);
}
