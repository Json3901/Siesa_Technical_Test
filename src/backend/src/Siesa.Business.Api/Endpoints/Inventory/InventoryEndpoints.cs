using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Application.Modules.Inventory.Queries;

namespace Siesa.Business.Api.Endpoints.Inventory;

public static class InventoryEndpoints
{
    public static IEndpointRouteBuilder MapInventoryEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/inventory", async (string? search, bool? lowStockOnly, IDispatcher dispatcher, CancellationToken ct)
                => Results.Ok(await dispatcher.QueryAsync(new GetInventoryQuery(search, lowStockOnly ?? false), ct)))
            .WithTags("Inventory");

        app.MapGet("/api/products/{id:long}/stock-movements", async (long id, IDispatcher dispatcher, CancellationToken ct)
                => Results.Ok(await dispatcher.QueryAsync(new GetStockMovementsQuery(id), ct)))
            .WithTags("Inventory");

        return app;
    }
}
