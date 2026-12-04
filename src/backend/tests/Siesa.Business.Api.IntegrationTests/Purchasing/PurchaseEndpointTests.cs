using System.Net;
using System.Net.Http.Json;
using Siesa.Business.Application.Modules.Catalog.Products;
using Siesa.Business.Application.Modules.Purchasing;
using Siesa.Business.Domain.Common;

namespace Siesa.Business.Api.IntegrationTests.Purchasing;

[Collection(ApiCollection.Name)]
public sealed class PurchaseEndpointTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private Task<HttpResponseMessage> PostAsync(long supplierId, params object[] lines)
        => _client.PostAsJsonAsync("/api/purchases", new { supplierId, lines });

    [Fact]
    public async Task Post_ConfirmsThePurchase_AndUpdatesStockAndAverageCost()
    {
        // HU-06.1: 10 x 100.00 then 10 x 140.00 → 20 units at 120.00.
        var supplier = await _client.CreateSupplierAsync();
        var product = await _client.CreateProductAsync();
        (await PostAsync(supplier.Id, new { productId = product.Id, quantity = 10, unitCost = 100m })).EnsureSuccessStatusCode();

        var response = await PostAsync(supplier.Id, new { productId = product.Id, quantity = 10, unitCost = 140m });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var purchase = await response.ReadAsync<PurchaseDto>();
        Assert.Equal(DocumentStatus.Confirmed, purchase.Status);
        Assert.Equal(1400m, purchase.TotalAmount);
        Assert.Equal($"PUR-{purchase.Id:D6}", purchase.Number);
        Assert.Equal(supplier.Name, purchase.SupplierName);
        Assert.Equal(product.Sku, Assert.Single(purchase.Lines).Sku);
        Assert.Equal($"/api/purchases/{purchase.Id}", response.Headers.Location!.ToString());
        Assert.Contains("\"status\":\"Confirmed\"", await response.Content.ReadAsStringAsync());

        var stocked = await _client.GetAsync<ProductDto>($"/api/products/{product.Id}");
        Assert.Equal(20, stocked.CurrentStock);
        Assert.Equal(120m, stocked.AverageCost);
    }

    [Fact]
    public async Task Post_Returns400_ForInvalidLines_WithoutChangingStock()
    {
        // HU-06.2
        var supplier = await _client.CreateSupplierAsync();
        var product = await _client.CreateProductAsync();

        var empty = await PostAsync(supplier.Id);
        var invalid = await PostAsync(supplier.Id, new { productId = product.Id, quantity = 0, unitCost = -1m });
        var missingLines = await _client.PostAsJsonAsync("/api/purchases", new { supplierId = supplier.Id });

        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, missingLines.StatusCode);
        var body = await invalid.Content.ReadAsStringAsync();
        Assert.Contains("Lines[0].Quantity", body);
        Assert.Contains("Lines[0].UnitCost", body);
        Assert.Equal(0, (await _client.GetAsync<ProductDto>($"/api/products/{product.Id}")).CurrentStock);
    }

    [Fact]
    public async Task Post_Returns400_WhenAProductIsRepeated()
    {
        // HU-06.3
        var supplier = await _client.CreateSupplierAsync();
        var product = await _client.CreateProductAsync();

        var response = await PostAsync(supplier.Id,
            new { productId = product.Id, quantity = 5, unitCost = 100m },
            new { productId = product.Id, quantity = 3, unitCost = 120m });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains($"Product '{product.Id}' appears more than once in the purchase.", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Post_Returns422_AndKeepsEveryLineUntouched_WhenAProductIsInactive()
    {
        // HU-06.4 + RN-04: the active product of the same purchase must not receive stock either.
        var supplier = await _client.CreateSupplierAsync();
        var active = await _client.CreateProductAsync();
        var inactive = await _client.CreateProductAsync();
        await _client.DeactivateAsync("/api/products", inactive.Id);

        var response = await PostAsync(supplier.Id,
            new { productId = active.Id, quantity = 5, unitCost = 10m },
            new { productId = inactive.Id, quantity = 5, unitCost = 10m });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(0, (await _client.GetAsync<ProductDto>($"/api/products/{active.Id}")).CurrentStock);
    }

    [Fact]
    public async Task Post_Returns422_WhenTheSupplierIsInactive_And404_WhenSomethingDoesNotExist()
    {
        var supplier = await _client.CreateSupplierAsync();
        var product = await _client.CreateProductAsync();
        await _client.DeactivateAsync("/api/suppliers", supplier.Id);
        var activeSupplier = await _client.CreateSupplierAsync();

        var inactiveSupplier = await PostAsync(supplier.Id, new { productId = product.Id, quantity = 1, unitCost = 1m });
        var missingSupplier = await PostAsync(999_999_999, new { productId = product.Id, quantity = 1, unitCost = 1m });
        var missingProduct = await PostAsync(activeSupplier.Id, new { productId = 999_999_999, quantity = 1, unitCost = 1m });

        Assert.Equal(HttpStatusCode.UnprocessableEntity, inactiveSupplier.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingSupplier.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, missingProduct.StatusCode);
    }

    [Fact]
    public async Task GetList_FiltersBySupplierAndStatus_NewestFirst()
    {
        // HU-10.1, HU-10.2
        var supplier = await _client.CreateSupplierAsync();
        var product = await _client.CreateProductAsync();
        var first = await (await PostAsync(supplier.Id, new { productId = product.Id, quantity = 1, unitCost = 1m })).ReadAsync<PurchaseDto>();
        var second = await (await PostAsync(supplier.Id, new { productId = product.Id, quantity = 2, unitCost = 1m })).ReadAsync<PurchaseDto>();

        var mine = await _client.GetAsync<List<PurchaseSummaryDto>>($"/api/purchases?supplierId={supplier.Id}&status=Confirmed");
        var cancelled = await _client.GetAsync<List<PurchaseSummaryDto>>($"/api/purchases?supplierId={supplier.Id}&status=Cancelled");

        Assert.Equal([second.Id, first.Id], mine.Select(row => row.Id));
        Assert.Equal((supplier.Name, 2m, 1), (mine[0].SupplierName, mine[0].TotalAmount, mine[0].LineCount));
        Assert.Empty(cancelled);
        Assert.Contains(await _client.GetAsync<List<PurchaseSummaryDto>>("/api/purchases"), row => row.Id == first.Id);
    }

    [Fact]
    public async Task GetById_ReturnsThePurchase_Or404()
    {
        var supplier = await _client.CreateSupplierAsync();
        var product = await _client.CreateProductAsync();
        var created = await (await PostAsync(supplier.Id, new { productId = product.Id, quantity = 2, unitCost = 3.5m })).ReadAsync<PurchaseDto>();

        var found = await _client.GetAsync<PurchaseDto>($"/api/purchases/{created.Id}");
        var missing = await _client.GetAsync(new Uri("/api/purchases/999999999", UriKind.Relative));

        Assert.Equal(7m, found.TotalAmount);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }
}
