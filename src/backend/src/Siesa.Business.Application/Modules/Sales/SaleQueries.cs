using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Domain.Common;

namespace Siesa.Business.Application.Modules.Sales;

/// <summary>Sales list filtered by customer and status, newest first (HU-11).</summary>
public sealed record GetSalesQuery(long? CustomerId, DocumentStatus? Status) : IQuery<IReadOnlyList<SaleSummaryDto>>;

public sealed class GetSalesHandler(ISaleReadService readService) : IQueryHandler<GetSalesQuery, IReadOnlyList<SaleSummaryDto>>
{
    public Task<IReadOnlyList<SaleSummaryDto>> HandleAsync(GetSalesQuery request, CancellationToken cancellationToken)
        => readService.SearchAsync(request.CustomerId, request.Status, cancellationToken);
}
