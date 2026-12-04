using System.Net;
using System.Net.Http.Json;
using Siesa.Business.Application.Modules.Catalog.Products;
using Siesa.Business.Application.Modules.Sales;
using Siesa.Business.Domain.Common;

namespace Siesa.Business.Api.IntegrationTests.Sales;

[Collection(ApiCollection.Name)]
public sealed class SaleEndpointTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private Task<HttpResponseMessage> PostAsync(long customerId, params object[] lines)
        => _client.PostAsJsonAsync("/api/sales", new { customerId, lines });

    private async Task<ProductDto> StockedProductAsync(int quantity, decimal unitCost, decimal salePrice = 200m)
    {
        var product = await _client.CreateProductAsync(salePrice);
        await _client.StockAsync(product.Id, quantity, unitCost);
        return product;
    }

    [Fact]
    public async Task Post_ConfirmsTheSale_FreezingPriceAndCost()
    {
        // HU-08.1: stock 10, price 200.00, average cost 120.00, sell 3.
        var customer = await _client.CreateCustomerAsync();
        var product = await StockedProductAsync(10, 120m);

        var response = await PostAsync(customer.Id, new { productId = product.Id, quantity = 3 });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var sale = await response.ReadAsync<SaleDto>();
        Assert.Equal((DocumentStatus.Confirmed, 600m), (sale.Status, sale.TotalAmount));
        var line = Assert.Single(sale.Lines);
        Assert.Equal((200m, 120m), (line.UnitPrice, line.UnitCostSnapshot));
        Assert.Equal($"/api/sales/{sale.Id}", response.Headers.Location!.ToString());
        Assert.Equal(7, (await _client.GetAsync<ProductDto>($"/api/products/{product.Id}")).CurrentStock);

        // RN-06: a later price change does not alter the sale.
        await _client.PutAsJsonAsync($"/api/products/{product.Id}", new { name = "Repriced", salePrice = 250m, minStockThreshold = 0 });
        var reloaded = await _client.GetAsync<SaleDto>($"/api/sales/{sale.Id}");
        Assert.Equal((200m, 600m), (reloaded.Lines[0].UnitPrice, reloaded.TotalAmount));
    }

    [Fact]
    public async Task Post_Returns409_AndChangesNothing_WhenAnyLineLacksStock()
    {
        // HU-08.2: A has 10, B has 2; selling A:3 and B:5 rejects the whole sale.
        var customer = await _client.CreateCustomerAsync();
        var a = await StockedProductAsync(10, 1m);
        var b = await StockedProductAsync(2, 1m);

        var response = await PostAsync(customer.Id, new { productId = a.Id, quantity = 3 }, new { productId = b.Id, quantity = 5 });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Contains($"Insufficient stock for product '{b.Sku}'", await response.Content.ReadAsStringAsync());
        Assert.Equal(10, (await _client.GetAsync<ProductDto>($"/api/products/{a.Id}")).CurrentStock);
        Assert.Equal(2, (await _client.GetAsync<ProductDto>($"/api/products/{b.Id}")).CurrentStock);
    }

    [Fact]
    public async Task Post_ConfirmsExactlyOneOfTwoSimultaneousSalesOfTheLastUnit()
    {
        // HU-08.3 / RN-08: real concurrency, two requests at the same time against PostgreSQL.
        var customer = await _client.CreateCustomerAsync();
        var product = await StockedProductAsync(1, 10m);
        using var other = factory.CreateClient();

        var responses = await Task.WhenAll(
            PostAsync(customer.Id, new { productId = product.Id, quantity = 1 }),
            other.PostAsJsonAsync("/api/sales", new { customerId = customer.Id, lines = new[] { new { productId = product.Id, quantity = 1 } } }));

        Assert.Equal(
            [HttpStatusCode.Created, HttpStatusCode.Conflict],
            responses.Select(response => response.StatusCode).Order());
        Assert.Equal(0, (await _client.GetAsync<ProductDto>($"/api/products/{product.Id}")).CurrentStock);
    }

    [Fact]
    public async Task Post_Returns400_ForRepeatedProductsOrInvalidLines()
    {
        // HU-08.4
        var customer = await _client.CreateCustomerAsync();
        var product = await StockedProductAsync(5, 1m);

        var repeated = await PostAsync(customer.Id, new { productId = product.Id, quantity = 1 }, new { productId = product.Id, quantity = 1 });
        var invalid = await PostAsync(customer.Id, new { productId = product.Id, quantity = 0 });
        var empty = await _client.PostAsJsonAsync("/api/sales", new { customerId = customer.Id });

        Assert.Equal(HttpStatusCode.BadRequest, repeated.StatusCode);
        Assert.Contains("appears more than once in the sale", await repeated.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
    }

    [Fact]
    public async Task Post_Returns422_ForInactiveCustomerOrProduct_And404_ForMissingOnes()
    {
        // HU-08.5
        var customer = await _client.CreateCustomerAsync();
        var inactiveCustomer = await _client.CreateCustomerAsync();
        await _client.DeactivateAsync("/api/customers", inactiveCustomer.Id);
        var product = await StockedProductAsync(5, 1m);
        var inactiveProduct = await StockedProductAsync(5, 1m);
        await _client.DeactivateAsync("/api/products", inactiveProduct.Id);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PostAsync(inactiveCustomer.Id, new { productId = product.Id, quantity = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await PostAsync(customer.Id, new { productId = inactiveProduct.Id, quantity = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(999_999_999, new { productId = product.Id, quantity = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await PostAsync(customer.Id, new { productId = 999_999_999, quantity = 1 })).StatusCode);
        Assert.Equal(5, (await _client.GetAsync<ProductDto>($"/api/products/{product.Id}")).CurrentStock);
    }

    [Fact]
    public async Task GetList_FiltersByCustomerAndStatus_NewestFirst()
    {
        // HU-11.1, HU-11.2
        var customer = await _client.CreateCustomerAsync();
        var product = await StockedProductAsync(5, 1m);
        var first = await (await PostAsync(customer.Id, new { productId = product.Id, quantity = 1 })).ReadAsync<SaleDto>();
        var second = await (await PostAsync(customer.Id, new { productId = product.Id, quantity = 2 })).ReadAsync<SaleDto>();

        var mine = await _client.GetAsync<List<SaleSummaryDto>>($"/api/sales?customerId={customer.Id}&status=Confirmed");

        Assert.Equal([second.Id, first.Id], mine.Select(row => row.Id));
        Assert.Equal((customer.Name, 400m, 1), (mine[0].CustomerName, mine[0].TotalAmount, mine[0].LineCount));
        Assert.Empty(await _client.GetAsync<List<SaleSummaryDto>>($"/api/sales?customerId={customer.Id}&status=Cancelled"));
        Assert.Contains(await _client.GetAsync<List<SaleSummaryDto>>("/api/sales"), row => row.Id == first.Id);
        Assert.Equal(HttpStatusCode.BadRequest, (await _client.GetAsync(new Uri("/api/sales?status=Nope", UriKind.Relative))).StatusCode);
    }

    [Fact]
    public async Task GetById_Returns404_ForAMissingSale()
        => Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(new Uri("/api/sales/999999999", UriKind.Relative))).StatusCode);
}
