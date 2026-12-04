using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Application.Common.Exceptions;

namespace Siesa.Business.Application.Modules.Catalog.Products;

/// <summary>Lists products filtered by SKU/name text and by status (HU-01).</summary>
public sealed record GetProductsQuery(string? Search, bool? IsActive) : IQuery<IReadOnlyList<ProductDto>>;

public sealed class GetProductsHandler(IProductReadService readService) : IQueryHandler<GetProductsQuery, IReadOnlyList<ProductDto>>
{
    public Task<IReadOnlyList<ProductDto>> HandleAsync(GetProductsQuery request, CancellationToken cancellationToken)
        => readService.SearchAsync(request.Search?.Trim(), request.IsActive, cancellationToken);
}

public sealed record GetProductByIdQuery(long Id) : IQuery<ProductDto>;

public sealed class GetProductByIdHandler(IProductReadService readService) : IQueryHandler<GetProductByIdQuery, ProductDto>
{
    public async Task<ProductDto> HandleAsync(GetProductByIdQuery request, CancellationToken cancellationToken)
        => await readService.GetByIdAsync(request.Id, cancellationToken) ?? throw new NotFoundException("Product", request.Id);
}
