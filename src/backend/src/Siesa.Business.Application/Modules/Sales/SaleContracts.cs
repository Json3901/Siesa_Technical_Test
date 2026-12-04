using Siesa.Business.Domain.Common;

namespace Siesa.Business.Application.Modules.Sales;

public sealed record SaleLineDto(
    long ProductId, string Sku, string ProductName, int Quantity, decimal UnitPrice, decimal UnitCostSnapshot, decimal LineTotal);

/// <summary>Sale with its frozen lines, as returned by the API (HU-08, HU-11).</summary>
public sealed record SaleDto(
    long Id,
    string Number,
    long CustomerId,
    string CustomerName,
    DocumentStatus Status,
    decimal TotalAmount,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CancelledAt,
    string? CancellationReason,
    IReadOnlyList<SaleLineDto> Lines);

/// <summary>Row of the sales list (HU-11).</summary>
public sealed record SaleSummaryDto(
    long Id,
    string Number,
    long CustomerId,
    string CustomerName,
    DocumentStatus Status,
    decimal TotalAmount,
    int LineCount,
    DateTimeOffset CreatedAt,
    DateTimeOffset? CancelledAt);

public interface ISaleReadService
{
    Task<SaleDto?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<SaleSummaryDto>> SearchAsync(long? customerId, DocumentStatus? status, CancellationToken cancellationToken = default);
}

public static class SaleNumbers
{
    public static string Format(long id) => Common.DocumentNumbers.Sale(id);
}
