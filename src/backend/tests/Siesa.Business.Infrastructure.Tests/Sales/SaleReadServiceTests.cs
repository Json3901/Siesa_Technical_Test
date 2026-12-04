using Microsoft.EntityFrameworkCore;
using Siesa.Business.Application.Common.Exceptions;
using Siesa.Business.Domain.Catalog;
using Siesa.Business.Domain.Common;
using Siesa.Business.Domain.Sales;
using Siesa.Business.Infrastructure.Persistence;
using Siesa.Business.Infrastructure.Persistence.ReadServices;

namespace Siesa.Business.Infrastructure.Tests.Sales;

[Collection(PostgresCollection.Name)]
public sealed class SaleReadServiceTests(PostgresFixture fixture)
{
    private static Sale NewSale(long customerId, long productId, DocumentStatus status = DocumentStatus.Confirmed) => new()
    {
        CustomerId = customerId, Status = status, TotalAmount = 600m, CreatedAt = TestData.Now,
        CancelledAt = status == DocumentStatus.Cancelled ? TestData.Now : null,
        Lines = [new SaleLine { ProductId = productId, Quantity = 3, UnitPrice = 200m, UnitCostSnapshot = 120.5m, LineTotal = 600m }],
    };

    [Fact]
    public async Task GetById_ReturnsTheFrozenLine_EvenAfterTheCatalogPriceChanges()
    {
        // RN-06
        var customer = await TestData.CustomerAsync(fixture, "Frozen Customer");
        var product = await TestData.ProductAsync(fixture, name: "Frozen product");
        await using var context = fixture.CreateContext();
        var sale = NewSale(customer.Id, product.Id);
        context.Add(sale);
        await context.SaveChangesAsync();
        await context.Set<Product>().Where(item => item.Id == product.Id).ExecuteUpdateAsync(set => set.SetProperty(item => item.SalePrice, 250m));

        var dto = await new SaleReadService(context).GetByIdAsync(sale.Id);

        Assert.NotNull(dto);
        Assert.Equal($"SAL-{sale.Id:D6}", dto.Number);
        Assert.Equal("Frozen Customer", dto.CustomerName);
        var line = Assert.Single(dto.Lines);
        Assert.Equal((200m, 120.5m, 600m, "Frozen product"), (line.UnitPrice, line.UnitCostSnapshot, line.LineTotal, line.ProductName));
        Assert.Null(await new SaleReadService(context).GetByIdAsync(-1));
    }

    [Fact]
    public async Task Search_FiltersByCustomerAndStatus_NewestFirst()
    {
        var customer = await TestData.CustomerAsync(fixture);
        var product = await TestData.ProductAsync(fixture);
        await using var context = fixture.CreateContext();
        var confirmed = NewSale(customer.Id, product.Id);
        var cancelled = NewSale(customer.Id, product.Id, DocumentStatus.Cancelled);
        context.AddRange(confirmed, cancelled);
        await context.SaveChangesAsync();
        var service = new SaleReadService(context);

        Assert.Equal([cancelled.Id, confirmed.Id], (await service.SearchAsync(customer.Id, null)).Select(row => row.Id));
        Assert.Equal(confirmed.Id, Assert.Single(await service.SearchAsync(customer.Id, DocumentStatus.Confirmed)).Id);
        Assert.Contains(await service.SearchAsync(null, DocumentStatus.Cancelled), row => row.Id == cancelled.Id && row.LineCount == 1);
        Assert.Contains(await service.SearchAsync(null, null), row => row.Id == confirmed.Id);
    }

    [Fact]
    public async Task SaleLines_AreUniquePerProduct()
    {
        var customer = await TestData.CustomerAsync(fixture);
        var product = await TestData.ProductAsync(fixture);
        await using var context = fixture.CreateContext();
        var sale = NewSale(customer.Id, product.Id);
        sale.Lines.Add(new SaleLine { ProductId = product.Id, Quantity = 1, UnitPrice = 1m, LineTotal = 1m });
        context.Add(sale);

        var error = await Assert.ThrowsAsync<ConflictException>(() => new UnitOfWork(context).SaveChangesAsync());
        Assert.Equal("Duplicate value", error.Title);
    }
}
