using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Application.Modules.Purchasing;
using Siesa.Business.Domain.Common;

namespace Siesa.Business.Api.Endpoints.Purchasing;

public sealed record PurchaseLineRequest(long ProductId, int Quantity, decimal UnitCost);

public sealed record CancelRequest(string? Reason);

public sealed record PurchaseRequest(long SupplierId, IReadOnlyList<PurchaseLineRequest>? Lines);

public static class PurchaseEndpoints
{
    public static IEndpointRouteBuilder MapPurchaseEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/purchases").WithTags("Purchases");

        group.MapGet("/", async (long? supplierId, DocumentStatus? status, IDispatcher dispatcher, CancellationToken ct)
            => Results.Ok(await dispatcher.QueryAsync(new GetPurchasesQuery(supplierId, status), ct)));

        group.MapGet("/{id:long}", async (long id, IDispatcher dispatcher, CancellationToken ct)
            => Results.Ok(await dispatcher.QueryAsync(new GetPurchaseByIdQuery(id), ct)));

        group.MapPost("/", async (PurchaseRequest request, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var lines = (request.Lines ?? []).Select(line => new CreatePurchaseLine(line.ProductId, line.Quantity, line.UnitCost)).ToList();
            var purchase = await dispatcher.SendAsync(new CreatePurchaseCommand(request.SupplierId, lines), ct);
            return Results.Created($"/api/purchases/{purchase.Id}", purchase);
        });

        group.MapPost("/{id:long}/cancel", async (long id, CancelRequest request, IDispatcher dispatcher, CancellationToken ct)
            => Results.Ok(await dispatcher.SendAsync(new CancelPurchaseCommand(id, request.Reason ?? string.Empty), ct)));

        return app;
    }
}
