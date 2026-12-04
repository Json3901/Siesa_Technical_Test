using System.Net;
using System.Net.Http.Json;
using Siesa.Business.Application.Modules.Catalog.Products;
using Siesa.Business.Application.Modules.Inventory.Adjustments;
using Siesa.Business.Application.Modules.Inventory.Queries;
using Siesa.Business.Domain.Inventory;

namespace Siesa.Business.Api.IntegrationTests.Inventory;

[Collection(ApiCollection.Name)]
public sealed class InventoryAdjustmentEndpointTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private Task<HttpResponseMessage> AdjustAsync(long productId, string type, int quantity, decimal? unitCost, string? reason = "Physical count")
        => _client.PostAsJsonAsync("/api/inventory-adjustments", new { productId, type, quantity, unitCost, reason });

    private Task<ProductDto> ProductAsync(long id) => _client.GetAsync<ProductDto>($"/api/products/{id}");

    [Fact]
    public async Task Adjustments_LoadCorrectAndTakeOutStock_FollowingTheAverageCost()
    {
        // HU-05.1, HU-05.2 and HU-05.4 in sequence.
        var product = await _client.CreateProductAsync();

        var initial = await AdjustAsync(product.Id, "In", 20, 40m, "Initial stock count");
        Assert.Equal(HttpStatusCode.Created, initial.StatusCode);
        var created = await initial.ReadAsync<InventoryAdjustmentDto>();
        Assert.Equal(($"ADJ-{created.Id:D6}", 20, 40m), (created.Number, created.BalanceAfter, created.AverageCostAfter));
        Assert.Equal($"/api/products/{product.Id}/stock-movements", initial.Headers.Location!.ToString());

        (await AdjustAsync(product.Id, "Out", 12, null, "Damaged units")).EnsureSuccessStatusCode();
        var afterExit = await ProductAsync(product.Id);
        Assert.Equal((8, 40m), (afterExit.CurrentStock, afterExit.AverageCost));

        var found = await (await AdjustAsync(product.Id, "In", 2, 50m, "Found in physical count")).ReadAsync<InventoryAdjustmentDto>();
        Assert.Equal((10, 42m), (found.BalanceAfter, found.AverageCostAfter));

        var ledger = await _client.GetAsync<List<StockMovementDto>>($"/api/products/{product.Id}/stock-movements");
        Assert.Equal(
            [StockMovementType.AdjustmentIn, StockMovementType.AdjustmentOut, StockMovementType.AdjustmentIn],
            ledger.Select(movement => movement.MovementType));
        Assert.Equal([20, 8, 10], ledger.Select(movement => movement.BalanceAfter));
        Assert.Equal((40m, StockReferenceType.InventoryAdjustment), (ledger[1].UnitCost, ledger[1].ReferenceType));
    }

    [Fact]
    public async Task Exit_Returns409_AndChangesNothing_WhenStockIsInsufficient()
    {
        // HU-05.3
        var product = await _client.CreateProductAsync();
        (await AdjustAsync(product.Id, "In", 2, 10m)).EnsureSuccessStatusCode();

        var response = await AdjustAsync(product.Id, "Out", 5, null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains($"Insufficient stock for product '{product.Sku}'", await response.Content.ReadAsStringAsync());
        Assert.Equal(2, (await ProductAsync(product.Id)).CurrentStock);
        Assert.Single(await _client.GetAsync<List<StockMovementDto>>($"/api/products/{product.Id}/stock-movements"));
    }

    [Fact]
    public async Task Post_Returns400_ForInvalidInput_404_ForMissing_And422_ForInactiveProducts()
    {
        // HU-05.5 and RN-10
        var product = await _client.CreateProductAsync();
        var inactive = await _client.CreateProductAsync();
        await _client.DeactivateAsync("/api/products", inactive.Id);

        Assert.Equal(HttpStatusCode.BadRequest, (await AdjustAsync(product.Id, "In", 1, 1m, "")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await AdjustAsync(product.Id, "In", 1, null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await AdjustAsync(product.Id, "Out", 1, 1m)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await AdjustAsync(product.Id, "Sideways", 1, 1m)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await AdjustAsync(999_999_999, "In", 1, 1m)).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await AdjustAsync(inactive.Id, "In", 1, 1m)).StatusCode);
        Assert.Equal(0, (await ProductAsync(product.Id)).CurrentStock);
    }
}
