using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Siesa.Business.Application.Modules.Catalog.Partners;
using Siesa.Business.Application.Modules.Catalog.Products;

namespace Siesa.Business.Api.IntegrationTests;

/// <summary>Creates data through the public API, so every test starts from rows that passed the real rules.</summary>
public static class ApiTestData
{
    /// <summary>Same JSON options as the API (enums as strings).</summary>
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Converters = { new JsonStringEnumConverter() } };

    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response)
        => (await response.Content.ReadFromJsonAsync<T>(Json))!;

    public static async Task<T> GetAsync<T>(this HttpClient client, string url)
        => (await client.GetFromJsonAsync<T>(url, Json))!;

    public static async Task<ProductDto> CreateProductAsync(this HttpClient client, decimal salePrice = 100m, int minStock = 0)
    {
        var response = await client.PostAsJsonAsync("/api/products",
            new { sku = $"it-{Guid.NewGuid():N}"[..18], name = "Integration product", salePrice, minStockThreshold = minStock });
        response.EnsureSuccessStatusCode();
        return await response.ReadAsync<ProductDto>();
    }

    public static async Task<PartnerDto> CreatePartnerAsync(this HttpClient client, string route, string name = "Integration partner")
    {
        var response = await client.PostAsJsonAsync(route, new { name });
        response.EnsureSuccessStatusCode();
        return await response.ReadAsync<PartnerDto>();
    }

    public static Task<PartnerDto> CreateSupplierAsync(this HttpClient client) => client.CreatePartnerAsync("/api/suppliers");

    public static Task<PartnerDto> CreateCustomerAsync(this HttpClient client) => client.CreatePartnerAsync("/api/customers");

    public static async Task DeactivateAsync(this HttpClient client, string route, long id)
        => (await client.PatchAsJsonAsync($"{route}/{id}/status", new { isActive = false })).EnsureSuccessStatusCode();

    /// <summary>Puts stock in a product through a real purchase (RN-02).</summary>
    public static async Task StockAsync(this HttpClient client, long productId, int quantity, decimal unitCost)
    {
        var supplier = await client.CreateSupplierAsync();
        var response = await client.PostAsJsonAsync("/api/purchases",
            new { supplierId = supplier.Id, lines = new[] { new { productId, quantity, unitCost } } });
        response.EnsureSuccessStatusCode();
    }
}
