using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Api.Endpoints.Purchasing;
using Siesa.Business.Application.Modules.Sales;
using Siesa.Business.Domain.Common;

namespace Siesa.Business.Api.Endpoints.Sales;

public sealed record SaleLineRequest(long ProductId, int Quantity);

public sealed record SaleRequest(long CustomerId, IReadOnlyList<SaleLineRequest>? Lines);

public static class SaleEndpoints
{
    public static IEndpointRouteBuilder MapSaleEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/sales").WithTags("Sales");

        group.MapGet("/", async (long? customerId, DocumentStatus? status, IDispatcher dispatcher, CancellationToken ct)
            => Results.Ok(await dispatcher.QueryAsync(new GetSalesQuery(customerId, status), ct)));

        group.MapGet("/{id:long}", async (long id, IDispatcher dispatcher, CancellationToken ct)
            => Results.Ok(await dispatcher.QueryAsync(new GetSaleByIdQuery(id), ct)));

        group.MapPost("/", async (SaleRequest request, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var lines = (request.Lines ?? []).Select(line => new CreateSaleLine(line.ProductId, line.Quantity)).ToList();
            var sale = await dispatcher.SendAsync(new CreateSaleCommand(request.CustomerId, lines), ct);
            return Results.Created($"/api/sales/{sale.Id}", sale);
        });

        group.MapPost("/{id:long}/cancel", async (long id, CancelRequest request, IDispatcher dispatcher, CancellationToken ct)
            => Results.Ok(await dispatcher.SendAsync(new CancelSaleCommand(id, request.Reason ?? string.Empty), ct)));

        return app;
    }
}
