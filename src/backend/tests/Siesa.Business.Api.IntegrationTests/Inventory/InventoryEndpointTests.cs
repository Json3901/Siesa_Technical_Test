using System.Net;
using System.Net.Http.Json;
using Siesa.Business.Application.Modules.Catalog.Products;
using Siesa.Business.Application.Modules.Inventory.Queries;
using Siesa.Business.Domain.Inventory;

namespace Siesa.Business.Api.IntegrationTests.Inventory;

[Collection(ApiCollection.Name)]
public sealed class InventoryEndpointTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task GetInventory_ValuesStockAndFlagsLowStock()
    {
        // HU-03.1: stock 3 at 50.00 with minimum 5.
        var low = await _client.CreateProductAsync(minStock: 5);
        await _client.StockAsync(low.Id, 3, 50m);
        var healthy = await _client.CreateProductAsync(minStock: 1);
        await _client.StockAsync(healthy.Id, 10, 2m);

        var item = Assert.Single(await _client.GetAsync<List<InventoryItemDto>>($"/api/inventory?search={low.Sku}"));
        var lowOnly = await _client.GetAsync<List<InventoryItemDto>>("/api/inventory?search=it-&lowStockOnly=true");
        var all = await _client.GetAsync<List<InventoryItemDto>>("/api/inventory");

        Assert.Equal((3, 50m, 150m, true), (item.CurrentStock, item.AverageCost, item.InventoryValue, item.LowStock));
        Assert.Contains(lowOnly, row => row.ProductId == low.Id);
        Assert.DoesNotContain(lowOnly, row => row.ProductId == healthy.Id);
        Assert.Contains(all, row => row.ProductId == healthy.Id && !row.LowStock && row.InventoryValue == 20m);
    }

    [Fact]
    public async Task GetStockMovements_ListsTheLedgerWithItsDocuments()
    {
        // HU-04.1 (purchase +10, sale -3) and RN-02: the last balance equals the current stock.
        var product = await _client.CreateProductAsync(salePrice: 200m);
        await _client.StockAsync(product.Id, 10, 120m);
        var customer = await _client.CreateCustomerAsync();
        (await _client.PostAsJsonAsync("/api/sales", new { customerId = customer.Id, lines = new[] { new { productId = product.Id, quantity = 3 } } }))
            .EnsureSuccessStatusCode();

        var movements = await _client.GetAsync<List<StockMovementDto>>($"/api/products/{product.Id}/stock-movements");

        Assert.Equal([StockMovementType.PurchaseIn, StockMovementType.SaleOut], movements.Select(movement => movement.MovementType));
        Assert.Equal([10, 7], movements.Select(movement => movement.BalanceAfter));
        Assert.Equal([StockReferenceType.Purchase, StockReferenceType.Sale], movements.Select(movement => movement.ReferenceType));
        Assert.StartsWith("SAL-", movements[1].ReferenceNumber);
        Assert.Equal(120m, movements[1].UnitCost);
        Assert.Equal(7, (await _client.GetAsync<ProductDto>($"/api/products/{product.Id}")).CurrentStock);
    }

    [Fact]
    public async Task GetStockMovements_Returns404_ForAMissingProduct()
        => Assert.Equal(HttpStatusCode.NotFound,
            (await _client.GetAsync(new Uri("/api/products/999999999/stock-movements", UriKind.Relative))).StatusCode);
}
