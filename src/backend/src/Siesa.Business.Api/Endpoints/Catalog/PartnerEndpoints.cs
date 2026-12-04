using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Application.Modules.Catalog.Partners;

namespace Siesa.Business.Api.Endpoints.Catalog;

public sealed record PartnerRequest(string Name, string? TaxId, string? Email, string? Phone);

/// <summary>HU-02: suppliers and customers expose the same routes.</summary>
public static class PartnerEndpoints
{
    public static IEndpointRouteBuilder MapPartnerEndpoints(this IEndpointRouteBuilder app)
    {
        Map(app, "/api/suppliers", "Suppliers",
            (search, isActive) => new GetSuppliersQuery(search, isActive),
            id => new GetSupplierByIdQuery(id),
            request => new CreateSupplierCommand(request.Name, request.TaxId, request.Email, request.Phone),
            (id, request) => new UpdateSupplierCommand(id, request.Name, request.TaxId, request.Email, request.Phone),
            (id, isActive) => new SetSupplierStatusCommand(id, isActive));

        Map(app, "/api/customers", "Customers",
            (search, isActive) => new GetCustomersQuery(search, isActive),
            id => new GetCustomerByIdQuery(id),
            request => new CreateCustomerCommand(request.Name, request.TaxId, request.Email, request.Phone),
            (id, request) => new UpdateCustomerCommand(id, request.Name, request.TaxId, request.Email, request.Phone),
            (id, isActive) => new SetCustomerStatusCommand(id, isActive));

        return app;
    }

    private static void Map(
        IEndpointRouteBuilder app,
        string route,
        string tag,
        Func<string?, bool?, IQuery<IReadOnlyList<PartnerDto>>> toSearchQuery,
        Func<long, IQuery<PartnerDto>> byId,
        Func<PartnerRequest, ICommand<PartnerDto>> create,
        Func<long, PartnerRequest, ICommand<PartnerDto>> update,
        Func<long, bool, ICommand> setStatus)
    {
        var group = app.MapGroup(route).WithTags(tag);

        group.MapGet("/", async (string? search, bool? isActive, IDispatcher dispatcher, CancellationToken ct)
            => Results.Ok(await dispatcher.QueryAsync(toSearchQuery(search, isActive), ct)));

        group.MapGet("/{id:long}", async (long id, IDispatcher dispatcher, CancellationToken ct)
            => Results.Ok(await dispatcher.QueryAsync(byId(id), ct)));

        group.MapPost("/", async (PartnerRequest request, IDispatcher dispatcher, CancellationToken ct) =>
        {
            var partner = await dispatcher.SendAsync(create(request), ct);
            return Results.Created($"{route}/{partner.Id}", partner);
        });

        group.MapPut("/{id:long}", async (long id, PartnerRequest request, IDispatcher dispatcher, CancellationToken ct)
            => Results.Ok(await dispatcher.SendAsync(update(id, request), ct)));

        group.MapPatch("/{id:long}/status", async (long id, StatusRequest request, IDispatcher dispatcher, CancellationToken ct) =>
        {
            await dispatcher.SendAsync(setStatus(id, request.IsActive), ct);
            return Results.NoContent();
        });
    }
}
