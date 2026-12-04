using Microsoft.EntityFrameworkCore;
using Npgsql;
using Siesa.Business.Domain.Common;
using Siesa.Business.Domain.Purchasing;
using Siesa.Business.Domain.Sales;
using Siesa.Business.Infrastructure.Persistence.Repositories;

namespace Siesa.Business.Infrastructure.Tests;

[Collection(PostgresCollection.Name)]
public sealed class DocumentRepositoryTests(PostgresFixture fixture)
{
    private async Task<Purchase> PurchaseAsync()
    {
        var supplier = await TestData.SupplierAsync(fixture);
        var product = await TestData.ProductAsync(fixture);
        await using var context = fixture.CreateContext();
        var purchase = new Purchase
        {
            SupplierId = supplier.Id, Status = DocumentStatus.Confirmed, TotalAmount = 10m, CreatedAt = TestData.Now,
            Lines = [new PurchaseLine { ProductId = product.Id, Quantity = 1, UnitCost = 10m, LineTotal = 10m }],
        };
        context.Add(purchase);
        await context.SaveChangesAsync();
        return purchase;
    }

    private async Task<Sale> SaleAsync()
    {
        var customer = await TestData.CustomerAsync(fixture);
        var product = await TestData.ProductAsync(fixture);
        await using var context = fixture.CreateContext();
        var sale = new Sale
        {
            CustomerId = customer.Id, Status = DocumentStatus.Confirmed, TotalAmount = 10m, CreatedAt = TestData.Now,
            Lines = [new SaleLine { ProductId = product.Id, Quantity = 1, UnitPrice = 10m, UnitCostSnapshot = 5m, LineTotal = 10m }],
        };
        context.Add(sale);
        await context.SaveChangesAsync();
        return sale;
    }

    [Fact]
    public async Task GetForUpdate_LoadsTheDocumentWithItsLines_OrNull()
    {
        var purchase = await PurchaseAsync();
        var sale = await SaleAsync();
        await using var context = fixture.CreateContext();
        await using var transaction = await context.Database.BeginTransactionAsync();

        var lockedPurchase = await new PurchaseRepository(context).GetForUpdateAsync(purchase.Id);
        var lockedSale = await new SaleRepository(context).GetForUpdateAsync(sale.Id);

        Assert.Equal(10m, Assert.Single(lockedPurchase!.Lines).UnitCost);
        Assert.Equal(5m, Assert.Single(lockedSale!.Lines).UnitCostSnapshot);
        Assert.Null(await new PurchaseRepository(context).GetForUpdateAsync(-1));
        Assert.Null(await new SaleRepository(context).GetForUpdateAsync(-1));
    }

    [Fact]
    public async Task GetForUpdate_BlocksASecondCancellationOfTheSameDocument()
    {
        // design.md §4.4: the document row is locked before the stock.
        var sale = await SaleAsync();
        var purchase = await PurchaseAsync();
        await using var first = fixture.CreateContext();
        await using var firstTransaction = await first.Database.BeginTransactionAsync();
        await new SaleRepository(first).GetForUpdateAsync(sale.Id);
        await new PurchaseRepository(first).GetForUpdateAsync(purchase.Id);

        await using var second = fixture.CreateContext();
        await using var secondTransaction = await second.Database.BeginTransactionAsync();
        await second.Database.ExecuteSqlRawAsync("SET LOCAL lock_timeout = '300ms'");
        var error = await Assert.ThrowsAnyAsync<Exception>(() => new SaleRepository(second).GetForUpdateAsync(sale.Id));

        var postgres = error as PostgresException ?? error.InnerException as PostgresException;
        Assert.Equal(PostgresErrorCodes.LockNotAvailable, postgres?.SqlState);
    }
}
