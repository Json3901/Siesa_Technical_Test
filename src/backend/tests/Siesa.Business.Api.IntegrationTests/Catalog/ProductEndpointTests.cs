using System.Net;
using System.Net.Http.Json;
using Siesa.Business.Application.Modules.Catalog.Products;

namespace Siesa.Business.Api.IntegrationTests.Catalog;

[Collection(ApiCollection.Name)]
public sealed class ProductEndpointTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private static string NewSku() => $"it-{Guid.NewGuid():N}"[..16];

    private async Task<ProductDto> CreateAsync(string? sku = null, string name = "Integration product")
    {
        var response = await _client.PostAsJsonAsync("/api/products", new { sku = sku ?? NewSku(), name, salePrice = 99.9m, minStockThreshold = 3 });
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ProductDto>())!;
    }

    [Fact]
    public async Task Post_CreatesTheProduct_WithNormalizedSkuAndZeroStock()
    {
        var sku = NewSku();
        var response = await _client.PostAsJsonAsync("/api/products", new { sku = $"  {sku} ", name = "Laptop", salePrice = 10m, minStockThreshold = 1 });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var product = await response.Content.ReadFromJsonAsync<ProductDto>();
        Assert.Equal(sku.ToUpperInvariant(), product!.Sku);
        Assert.Equal(0, product.CurrentStock);
        Assert.Equal(0m, product.AverageCost);
        Assert.True(product.IsActive);
        Assert.Equal($"/api/products/{product.Id}", response.Headers.Location!.ToString());
    }

    [Fact]
    public async Task Post_Returns409_WhenTheSkuIsDuplicated_IgnoringCase()
    {
        var sku = NewSku();
        await CreateAsync(sku);

        var response = await _client.PostAsJsonAsync("/api/products", new { sku = sku.ToUpperInvariant(), name = "Other", salePrice = 1m, minStockThreshold = 0 });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Post_Returns400_WhenTheBodyIsInvalid()
    {
        var response = await _client.PostAsJsonAsync("/api/products", new { sku = "", name = "", salePrice = -1m, minStockThreshold = -1 });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("Sku", body);
        Assert.Contains("SalePrice", body);
    }

    [Fact]
    public async Task GetList_FiltersBySearchAndStatus()
    {
        var marker = Guid.NewGuid().ToString("N")[..8];
        var product = await CreateAsync(name: $"Monitor {marker}");

        var found = await _client.GetFromJsonAsync<List<ProductDto>>($"/api/products?search={marker}&isActive=true");
        var none = await _client.GetFromJsonAsync<List<ProductDto>>($"/api/products?search={marker}&isActive=false");

        Assert.Equal(product.Id, Assert.Single(found!).Id);
        Assert.Empty(none!);
    }

    [Fact]
    public async Task GetById_ReturnsTheProduct_Or404()
    {
        var product = await CreateAsync();

        var found = await _client.GetFromJsonAsync<ProductDto>($"/api/products/{product.Id}");
        var missing = await _client.GetAsync(new Uri("/api/products/999999999", UriKind.Relative));

        Assert.Equal(product.Sku, found!.Sku);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task Put_UpdatesEditableFields_AndKeepsTheSku()
    {
        var product = await CreateAsync();

        var response = await _client.PutAsJsonAsync($"/api/products/{product.Id}", new { name = "Renamed", salePrice = 5.5m, minStockThreshold = 8 });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var updated = await response.Content.ReadFromJsonAsync<ProductDto>();
        Assert.Equal("Renamed", updated!.Name);
        Assert.Equal(5.5m, updated.SalePrice);
        Assert.Equal(8, updated.MinStockThreshold);
        Assert.Equal(product.Sku, updated.Sku);

        var missing = await _client.PutAsJsonAsync("/api/products/999999999", new { name = "X", salePrice = 1m, minStockThreshold = 0 });
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }

    [Fact]
    public async Task PatchStatus_DeactivatesAndReactivates()
    {
        var product = await CreateAsync();

        var deactivate = await _client.PatchAsJsonAsync($"/api/products/{product.Id}/status", new { isActive = false });
        Assert.Equal(HttpStatusCode.NoContent, deactivate.StatusCode);
        Assert.False((await _client.GetFromJsonAsync<ProductDto>($"/api/products/{product.Id}"))!.IsActive);

        await _client.PatchAsJsonAsync($"/api/products/{product.Id}/status", new { isActive = true });
        Assert.True((await _client.GetFromJsonAsync<ProductDto>($"/api/products/{product.Id}"))!.IsActive);

        var missing = await _client.PatchAsJsonAsync("/api/products/999999999/status", new { isActive = false });
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
    }
}
