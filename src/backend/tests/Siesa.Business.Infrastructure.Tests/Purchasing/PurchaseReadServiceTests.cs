using Siesa.Business.Domain.Common;
using Siesa.Business.Domain.Purchasing;
using Siesa.Business.Infrastructure.Persistence.ReadServices;

namespace Siesa.Business.Infrastructure.Tests.Purchasing;

[Collection(PostgresCollection.Name)]
public sealed class PurchaseReadServiceTests(PostgresFixture fixture)
{
    [Fact]
    public async Task GetById_ReturnsTheHeaderSupplierAndLines()
    {
        var supplier = await TestData.SupplierAsync(fixture, "Lines Supplier");
        var first = await TestData.ProductAsync(fixture, name: "First");
        var second = await TestData.ProductAsync(fixture, name: "Second");
        await using var context = fixture.CreateContext();
        var purchase = new Purchase
        {
            SupplierId = supplier.Id, TotalAmount = 25m, CreatedAt = TestData.Now,
            Lines =
            [
                new PurchaseLine { ProductId = first.Id, Quantity = 2, UnitCost = 5m, LineTotal = 10m },
                new PurchaseLine { ProductId = second.Id, Quantity = 3, UnitCost = 5m, LineTotal = 15m },
            ],
        };
        context.Add(purchase);
        await context.SaveChangesAsync();

        var dto = await new PurchaseReadService(context).GetByIdAsync(purchase.Id);

        Assert.NotNull(dto);
        Assert.Equal($"PUR-{purchase.Id:D6}", dto.Number);
        Assert.Equal("Lines Supplier", dto.SupplierName);
        Assert.Equal(DocumentStatus.Confirmed, dto.Status);
        Assert.Equal(25m, dto.TotalAmount);
        Assert.Equal(["First", "Second"], dto.Lines.Select(line => line.ProductName));
        Assert.Equal(first.Sku, dto.Lines[0].Sku);
        Assert.Null(await new PurchaseReadService(context).GetByIdAsync(-1));
    }

    [Fact]
    public async Task Search_FiltersBySupplierAndStatus_NewestFirst()
    {
        var supplier = await TestData.SupplierAsync(fixture);
        var product = await TestData.ProductAsync(fixture);
        await using var context = fixture.CreateContext();
        Purchase NewPurchase(DocumentStatus status) => new()
        {
            SupplierId = supplier.Id, Status = status, TotalAmount = 1m, CreatedAt = TestData.Now,
            CancelledAt = status == DocumentStatus.Cancelled ? TestData.Now : null,
            Lines = [new PurchaseLine { ProductId = product.Id, Quantity = 1, UnitCost = 1m, LineTotal = 1m }],
        };
        var confirmed = NewPurchase(DocumentStatus.Confirmed);
        var cancelled = NewPurchase(DocumentStatus.Cancelled);
        context.AddRange(confirmed, cancelled);
        await context.SaveChangesAsync();
        var service = new PurchaseReadService(context);

        var bySupplier = await service.SearchAsync(supplier.Id, null);
        Assert.Equal([cancelled.Id, confirmed.Id], bySupplier.Select(row => row.Id));
        Assert.All(bySupplier, row => Assert.Equal(1, row.LineCount));

        Assert.Equal(cancelled.Id, Assert.Single(await service.SearchAsync(supplier.Id, DocumentStatus.Cancelled)).Id);
        Assert.Contains(await service.SearchAsync(null, DocumentStatus.Confirmed), row => row.Id == confirmed.Id);
        Assert.Contains(await service.SearchAsync(null, null), row => row.Id == cancelled.Id);
    }
}
