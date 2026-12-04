using Microsoft.EntityFrameworkCore;
using Siesa.Business.Domain.Catalog;
using Siesa.Business.Domain.Common;
using Siesa.Business.Domain.Inventory;
using Siesa.Business.Domain.Purchasing;
using Siesa.Business.Infrastructure.Persistence.ReadServices;

namespace Siesa.Business.Infrastructure.Tests.Inventory;

[Collection(PostgresCollection.Name)]
public sealed class InventoryReadServiceTests(PostgresFixture fixture)
{
    [Fact]
    public async Task Search_ReturnsBalancesBySkuOrName_IncludingProductsWithoutStockRow()
    {
        var marker = Guid.NewGuid().ToString("N")[..8];
        var stocked = await TestData.ProductAsync(fixture, stock: 3, averageCost: 50m, name: $"Inv {marker} stocked");
        await using var context = fixture.CreateContext();
        var bare = new Product { Sku = TestData.NewSku(), Name = $"Inv {marker} bare", MinStockThreshold = 4, IsActive = true, CreatedAt = TestData.Now, UpdatedAt = TestData.Now };
        context.Add(bare);
        await context.SaveChangesAsync();
        var service = new InventoryReadService(context);

        var rows = await service.SearchAsync(marker);
        var bySku = await service.SearchAsync(stocked.Sku.ToLowerInvariant());

        Assert.Equal(2, rows.Count);
        Assert.Equal((3, 50m), rows.Where(row => row.ProductId == stocked.Id).Select(row => (row.CurrentStock, row.AverageCost)).Single());
        Assert.Equal((0, 0m, 4), rows.Where(row => row.ProductId == bare.Id).Select(row => (row.CurrentStock, row.AverageCost, row.MinStockThreshold)).Single());
        Assert.Equal(stocked.Id, Assert.Single(bySku).ProductId);
        Assert.Contains(await service.SearchAsync(null), row => row.ProductId == bare.Id);
    }

    [Fact]
    public async Task GetMovements_ReturnsTheLedgerInOrder_OrNullForAMissingProduct()
    {
        var product = await TestData.ProductAsync(fixture);
        var supplier = await TestData.SupplierAsync(fixture);
        await using var context = fixture.CreateContext();
        var purchase = new Purchase { SupplierId = supplier.Id, Status = DocumentStatus.Confirmed, TotalAmount = 1m, CreatedAt = TestData.Now };
        context.Add(purchase);
        await context.SaveChangesAsync();
        StockMovement Movement(int quantity, int balance) => new()
        {
            ProductId = product.Id, MovementType = StockMovementType.PurchaseIn, Quantity = quantity, UnitCost = 1m,
            BalanceAfter = balance, AverageCostAfter = 1m, PurchaseId = purchase.Id, CreatedAt = TestData.Now,
        };
        context.AddRange(Movement(10, 10), Movement(5, 15));
        await context.SaveChangesAsync();
        var service = new InventoryReadService(context);

        var movements = await service.GetMovementsAsync(product.Id);

        Assert.NotNull(movements);
        Assert.Equal([10, 15], movements.Select(movement => movement.BalanceAfter));
        Assert.Empty((await service.GetMovementsAsync((await TestData.ProductAsync(fixture)).Id))!);
        Assert.Null(await service.GetMovementsAsync(-1));
    }
}
