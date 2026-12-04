using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Application.Modules.Inventory.Adjustments;
using Siesa.Business.Domain.Inventory;

namespace Siesa.Business.Api.Endpoints.Inventory;

public sealed record InventoryAdjustmentRequest(long ProductId, AdjustmentType Type, int Quantity, decimal? UnitCost, string? Reason);

public static class InventoryAdjustmentEndpoints
{
    public static IEndpointRouteBuilder MapInventoryAdjustmentEndpoints(this IEndpointRouteBuilder app)
    {
        // The adjustment is read through the product ledger, so the Location points there.
        app.MapPost("/api/inventory-adjustments", async (InventoryAdjustmentRequest request, IDispatcher dispatcher, CancellationToken ct) =>
            {
                var adjustment = await dispatcher.SendAsync(
                    new CreateInventoryAdjustmentCommand(request.ProductId, request.Type, request.Quantity, request.UnitCost, request.Reason ?? string.Empty), ct);
                return Results.Created($"/api/products/{adjustment.ProductId}/stock-movements", adjustment);
            })
            .WithTags("Inventory");

        return app;
    }
}
