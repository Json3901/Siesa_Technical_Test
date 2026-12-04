using Microsoft.EntityFrameworkCore;
using Npgsql;
using Siesa.Business.Application.Common.Exceptions;
using Siesa.Business.Domain.Common;
using Siesa.Business.Domain.Inventory;
using Siesa.Business.Domain.Purchasing;
using Siesa.Business.Infrastructure.Persistence;
using Siesa.Business.Infrastructure.Persistence.Repositories;

namespace Siesa.Business.Infrastructure.Tests.Inventory;

[Collection(PostgresCollection.Name)]
public sealed class StockLedgerPersistenceTests(PostgresFixture fixture)
{
    private async Task<(long ProductId, long PurchaseId)> PurchaseWithMovementAsync()
    {
        var product = await TestData.ProductAsync(fixture, stock: 5, averageCost: 2m);
        var supplier = await TestData.SupplierAsync(fixture);
        await using var context = fixture.CreateContext();
        var purchase = new Purchase
        {
            SupplierId = supplier.Id, TotalAmount = 10m, CreatedAt = TestData.Now,
            Lines = [new PurchaseLine { ProductId = product.Id, Quantity = 5, UnitCost = 2m, LineTotal = 10m }],
        };
        context.Add(purchase);
        await context.SaveChangesAsync();
        context.Add(Movement(product.Id, purchase.Id));
        await context.SaveChangesAsync();
        return (product.Id, purchase.Id);
    }

    private static StockMovement Movement(long productId, long? purchaseId) => new()
    {
        ProductId = productId, MovementType = StockMovementType.PurchaseIn, Quantity = 5, UnitCost = 2m,
        BalanceAfter = 5, AverageCostAfter = 2m, PurchaseId = purchaseId, CreatedAt = TestData.Now,
    };

    [Fact]
    public async Task GetForUpdate_ReturnsTheBalancesOrderedById()
    {
        var first = await TestData.ProductAsync(fixture, stock: 1);
        var second = await TestData.ProductAsync(fixture, stock: 2);

        await using var context = fixture.CreateContext();
        await using var transaction = await context.Database.BeginTransactionAsync();
        var stocks = await new ProductStockRepository(context).GetForUpdateAsync([second.Id, first.Id, second.Id]);

        Assert.Equal([first.Id, second.Id], stocks.Select(stock => stock.Id));
        Assert.Equal([1, 2], stocks.Select(stock => stock.CurrentStock));
    }

    [Fact]
    public async Task GetForUpdate_BlocksOtherTransactions_UntilTheFirstOneEnds()
    {
        // RN-08: a second sale of the same product waits for the first one instead of reading a stale balance.
        var product = await TestData.ProductAsync(fixture, stock: 3);

        await using var first = fixture.CreateContext();
        await using var firstTransaction = await first.Database.BeginTransactionAsync();
        await new ProductStockRepository(first).GetForUpdateAsync([product.Id]);

        await using var second = fixture.CreateContext();
        await using (var secondTransaction = await second.Database.BeginTransactionAsync())
        {
            await second.Database.ExecuteSqlRawAsync("SET LOCAL lock_timeout = '300ms'");
            // EF wraps the provider error; the root cause must be PostgreSQL's lock timeout.
            var error = await Assert.ThrowsAnyAsync<Exception>(() => new ProductStockRepository(second).GetForUpdateAsync([product.Id]));
            var postgres = error as PostgresException ?? error.InnerException as PostgresException;
            Assert.Equal(PostgresErrorCodes.LockNotAvailable, postgres?.SqlState);
        }

        await firstTransaction.CommitAsync();
        await using var third = fixture.CreateContext();
        await using var thirdTransaction = await third.Database.BeginTransactionAsync();
        Assert.Single(await new ProductStockRepository(third).GetForUpdateAsync([product.Id]));
    }

    [Fact]
    public async Task StockMovements_CannotBeUpdatedOrDeleted()
    {
        // RN-07: the ledger is append-only (database trigger).
        var (productId, _) = await PurchaseWithMovementAsync();

        await using var context = fixture.CreateContext();
        var update = await Assert.ThrowsAsync<PostgresException>(() => context.Database.ExecuteSqlRawAsync(
            "UPDATE inventory.stock_movements SET quantity = 99 WHERE product_id = {0}", productId));
        var delete = await Assert.ThrowsAsync<PostgresException>(() => context.Database.ExecuteSqlRawAsync(
            "DELETE FROM inventory.stock_movements WHERE product_id = {0}", productId));

        Assert.Contains("immutable (UPDATE", update.MessageText);
        Assert.Contains("immutable (DELETE", delete.MessageText);
    }

    [Fact]
    public async Task StockMovements_RequireExactlyOneSourceDocument()
    {
        var product = await TestData.ProductAsync(fixture);

        await using var context = fixture.CreateContext();
        context.Add(Movement(product.Id, purchaseId: null));

        var error = await Assert.ThrowsAsync<ConflictException>(() => new UnitOfWork(context).SaveChangesAsync());
        Assert.Contains("ck_stock_movements_single_source", error.Message);
    }

    [Fact]
    public async Task ProductStocks_CannotGoNegative()
    {
        // RN-03, second barrier after the inventory service.
        var product = await TestData.ProductAsync(fixture, stock: 1);

        await using var context = fixture.CreateContext();
        var stock = await context.Set<ProductStock>().SingleAsync(item => item.Id == product.Id);
        stock.CurrentStock = -1;

        var error = await Assert.ThrowsAsync<ConflictException>(() => new UnitOfWork(context).SaveChangesAsync());
        Assert.Contains("ck_product_stocks_current_stock", error.Message);
    }

    [Fact]
    public async Task PurchaseLines_AreUniquePerProduct()
    {
        // HU-06.3, second barrier after the validator.
        var (productId, purchaseId) = await PurchaseWithMovementAsync();

        await using var context = fixture.CreateContext();
        context.Add(new PurchaseLine { PurchaseId = purchaseId, ProductId = productId, Quantity = 1, UnitCost = 1m, LineTotal = 1m });

        var error = await Assert.ThrowsAsync<ConflictException>(() => new UnitOfWork(context).SaveChangesAsync());
        Assert.Equal("Duplicate value", error.Title);
    }

    [Fact]
    public async Task Purchases_MustBeConsistentWithTheirCancellation()
    {
        var (_, purchaseId) = await PurchaseWithMovementAsync();

        await using var context = fixture.CreateContext();
        var purchase = await context.Set<Purchase>().SingleAsync(item => item.Id == purchaseId);
        purchase.Status = DocumentStatus.Cancelled; // without cancelled_at

        var error = await Assert.ThrowsAsync<ConflictException>(() => new UnitOfWork(context).SaveChangesAsync());
        Assert.Contains("ck_purchases_cancellation", error.Message);
    }
}
