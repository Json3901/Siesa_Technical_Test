using System.Net;
using System.Net.Http.Json;
using Siesa.Business.Application.Modules.Catalog.Products;
using Siesa.Business.Application.Modules.Inventory.Queries;
using Siesa.Business.Application.Modules.Purchasing;
using Siesa.Business.Application.Modules.Sales;
using Siesa.Business.Domain.Common;
using Siesa.Business.Domain.Inventory;

namespace Siesa.Business.Api.IntegrationTests;

[Collection(ApiCollection.Name)]
public sealed class CancellationEndpointTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<PurchaseDto> PurchaseAsync(long productId, int quantity, decimal unitCost)
    {
        var supplier = await _client.CreateSupplierAsync();
        var response = await _client.PostAsJsonAsync("/api/purchases", new { supplierId = supplier.Id, lines = new[] { new { productId, quantity, unitCost } } });
        response.EnsureSuccessStatusCode();
        return await response.ReadAsync<PurchaseDto>();
    }

    private async Task<SaleDto> SaleAsync(long productId, int quantity)
    {
        var customer = await _client.CreateCustomerAsync();
        var response = await _client.PostAsJsonAsync("/api/sales", new { customerId = customer.Id, lines = new[] { new { productId, quantity } } });
        response.EnsureSuccessStatusCode();
        return await response.ReadAsync<SaleDto>();
    }

    private Task<HttpResponseMessage> CancelAsync(string route, long id, string? reason = "Registered by mistake")
        => _client.PostAsJsonAsync($"{route}/{id}/cancel", new { reason });

    private Task<ProductDto> ProductAsync(long id) => _client.GetAsync<ProductDto>($"/api/products/{id}");

    private Task<List<StockMovementDto>> LedgerAsync(long id) => _client.GetAsync<List<StockMovementDto>>($"/api/products/{id}/stock-movements");

    [Fact]
    public async Task CancelPurchase_TakesTheUnitsOut_AtTheOriginalCost_KeepingTheAverage()
    {
        // HU-07.1: purchase of 10 while the product has 15 → 5; PurchaseCancelOut at the line cost.
        var product = await _client.CreateProductAsync();
        await PurchaseAsync(product.Id, 5, 100m);
        var purchase = await PurchaseAsync(product.Id, 10, 130m);
        var averageBefore = (await ProductAsync(product.Id)).AverageCost;

        var response = await CancelAsync("/api/purchases", purchase.Id, "  Wrong supplier ");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var cancelled = await response.ReadAsync<PurchaseDto>();
        Assert.Equal((DocumentStatus.Cancelled, "Wrong supplier"), (cancelled.Status, cancelled.CancellationReason));
        Assert.NotNull(cancelled.CancelledAt);
        var stocked = await ProductAsync(product.Id);
        Assert.Equal((5, averageBefore), (stocked.CurrentStock, stocked.AverageCost));
        var last = (await LedgerAsync(product.Id))[^1];
        Assert.Equal((StockMovementType.PurchaseCancelOut, 10, 130m, 5, purchase.Number), (last.MovementType, last.Quantity, last.UnitCost, last.BalanceAfter, last.ReferenceNumber));
    }

    [Fact]
    public async Task CancelPurchase_Returns409_WhenTheUnitsWereAlreadySold_OrItIsAlreadyCancelled()
    {
        // HU-07.2 and HU-07.3
        var product = await _client.CreateProductAsync();
        var purchase = await PurchaseAsync(product.Id, 10, 1m);
        await SaleAsync(product.Id, 6);

        var blocked = await CancelAsync("/api/purchases", purchase.Id);

        Assert.Equal(HttpStatusCode.Conflict, blocked.StatusCode);
        Assert.Contains($"Cannot cancel purchase: insufficient stock to reverse product '{product.Sku}'", await blocked.Content.ReadAsStringAsync());
        Assert.Equal(4, (await ProductAsync(product.Id)).CurrentStock);
        Assert.Equal(DocumentStatus.Confirmed, (await _client.GetAsync<PurchaseDto>($"/api/purchases/{purchase.Id}")).Status);

        var other = await PurchaseAsync(product.Id, 2, 1m);
        (await CancelAsync("/api/purchases", other.Id)).EnsureSuccessStatusCode();
        var again = await CancelAsync("/api/purchases", other.Id);
        Assert.Equal(HttpStatusCode.Conflict, again.StatusCode);
        Assert.Equal(4, (await ProductAsync(product.Id)).CurrentStock);
    }

    [Fact]
    public async Task CancelSale_ReturnsTheUnits_AndCompletesTheLedger()
    {
        // HU-09.1 and HU-04.1: purchase +10, sale -3, sale cancellation +3 → balances 10, 7, 10.
        var product = await _client.CreateProductAsync(salePrice: 200m);
        await PurchaseAsync(product.Id, 10, 120m);
        var sale = await SaleAsync(product.Id, 3);

        var response = await CancelAsync("/api/sales", sale.Id, "Customer returned order");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(DocumentStatus.Cancelled, (await response.ReadAsync<SaleDto>()).Status);
        var ledger = await LedgerAsync(product.Id);
        Assert.Equal(
            [StockMovementType.PurchaseIn, StockMovementType.SaleOut, StockMovementType.SaleCancelIn],
            ledger.Select(movement => movement.MovementType));
        Assert.Equal([10, 7, 10], ledger.Select(movement => movement.BalanceAfter));
        Assert.Equal(120m, ledger[^1].UnitCost);
        var stocked = await ProductAsync(product.Id);
        Assert.Equal((10, 120m), (stocked.CurrentStock, stocked.AverageCost));
        var listed = await _client.GetAsync<List<SaleSummaryDto>>($"/api/sales?status=Cancelled&customerId={sale.CustomerId}");
        Assert.Equal(sale.Id, Assert.Single(listed).Id);
    }

    [Fact]
    public async Task CancelSale_TwiceAtTheSameTime_ReturnsTheUnitsOnlyOnce()
    {
        // HU-09.2 with real concurrency: the document lock serializes both requests.
        var product = await _client.CreateProductAsync();
        await PurchaseAsync(product.Id, 5, 1m);
        var sale = await SaleAsync(product.Id, 2);
        using var other = factory.CreateClient();

        var responses = await Task.WhenAll(
            CancelAsync("/api/sales", sale.Id),
            other.PostAsJsonAsync($"/api/sales/{sale.Id}/cancel", new { reason = "Duplicated click" }));

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], responses.Select(response => response.StatusCode).Order());
        Assert.Equal(5, (await ProductAsync(product.Id)).CurrentStock);
        Assert.Single(await LedgerAsync(product.Id), movement => movement.MovementType == StockMovementType.SaleCancelIn);
    }

    [Theory]
    [InlineData("/api/purchases")]
    [InlineData("/api/sales")]
    public async Task Cancel_Returns400_WithoutReason_And404_ForMissingDocuments(string route)
    {
        Assert.Equal(HttpStatusCode.BadRequest, (await CancelAsync(route, 1, "  ")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await CancelAsync(route, 1, null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await CancelAsync(route, 999_999_999)).StatusCode);
    }
}
