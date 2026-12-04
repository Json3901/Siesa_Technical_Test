using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Domain.Common;

namespace Siesa.Business.Application.Modules.Purchasing;

/// <summary>Purchases list filtered by supplier and status, newest first (HU-10).</summary>
public sealed record GetPurchasesQuery(long? SupplierId, DocumentStatus? Status) : IQuery<IReadOnlyList<PurchaseSummaryDto>>;

public sealed class GetPurchasesHandler(IPurchaseReadService readService) : IQueryHandler<GetPurchasesQuery, IReadOnlyList<PurchaseSummaryDto>>
{
    public Task<IReadOnlyList<PurchaseSummaryDto>> HandleAsync(GetPurchasesQuery request, CancellationToken cancellationToken)
        => readService.SearchAsync(request.SupplierId, request.Status, cancellationToken);
}
