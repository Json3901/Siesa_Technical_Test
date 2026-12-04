using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Application.Modules.Catalog.Products;

namespace Siesa.Business.Api.Endpoints.Catalog;

public sealed record ProductRequest(string Sku, string Name, decimal SalePrice, int MinStockThreshold);

public sealed record UpdateProductRequest(string Name, decimal SalePrice, int MinStockThreshold);

public sealed record StatusRequest(bool IsActive);

public static class ProductEndpoints
{
    public static IEndpointRouteBuilder MapProductEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/products").WithTags("Products");

        group.MapGet("/", async (string? search, bool? isActive, IDispatcher dispatcher, CancellationToken ct)
            => Results.Ok(await dispatcher.QueryAsync(new GetProductsQuery(search, isActive), ct)));

        group.MapGet("/{id:long}", async (long id, IDispatcher dispatcher, CancellationToken ct)
            => Results.Ok(await dispatcher.QueryAsync(new GetProductByIdQuery(id), ct)));

        group.MapPost("/", async (ProductRequest request, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var product = await dispatcher.SendAsync(
                new CreateProductCommand(request.Sku, request.Name, request.SalePrice, request.MinStockThreshold), ct);
            return Results.Created($"/api/products/{product.Id}", product);
        });

        group.MapPut("/{id:long}", async (long id, UpdateProductRequest request, IDispatcher dispatcher, CancellationToken ct)
            => Results.Ok(await dispatcher.SendAsync(
                new UpdateProductCommand(id, request.Name, request.SalePrice, request.MinStockThreshold), ct)));

        group.MapPatch("/{id:long}/status", async (long id, StatusRequest request, IDispatcher dispatcher, CancellationToken ct) =>
        {
            await dispatcher.SendAsync(new SetProductStatusCommand(id, request.IsActive), ct);
            return Results.NoContent();
        });

        return app;
    }
}
