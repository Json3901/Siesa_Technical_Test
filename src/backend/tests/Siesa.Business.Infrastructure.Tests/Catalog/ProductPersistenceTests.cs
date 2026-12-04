using Siesa.Business.Application.Common.Exceptions;
using Siesa.Business.Domain.Catalog;
using Siesa.Business.Domain.Inventory;
using Siesa.Business.Infrastructure.Persistence;
using Siesa.Business.Infrastructure.Persistence.ReadServices;
using Siesa.Business.Infrastructure.Persistence.Repositories;

namespace Siesa.Business.Infrastructure.Tests.Catalog;

[Collection(PostgresCollection.Name)]
public sealed class ProductPersistenceTests(PostgresFixture fixture)
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);

    private static string NewSku() => $"T-{Guid.NewGuid():N}"[..20].ToUpperInvariant();

    private static Product NewProduct(string sku, string name = "Test product", bool isActive = true) => new()
    {
        Sku = sku, Name = name, SalePrice = 12.5m, MinStockThreshold = 2, IsActive = isActive, CreatedAt = Now, UpdatedAt = Now,
    };

    private async Task<Product> InsertAsync(Product product, int stock = 0, decimal cost = 0m)
    {
        await using var context = fixture.CreateContext();
        var unitOfWork = new UnitOfWork(context);
        await new ProductRepository(context).AddAsync(product);
        await unitOfWork.SaveChangesAsync();
        await new Repository<ProductStock>(context).AddAsync(new ProductStock { Id = product.Id, CurrentStock = stock, AverageCost = cost, UpdatedAt = Now });
        await unitOfWork.SaveChangesAsync();
        return product;
    }

    [Fact]
    public async Task Repository_AddsFindsAndUpdatesProducts()
    {
        var product = await InsertAsync(NewProduct(NewSku()));

        await using (var context = fixture.CreateContext())
        {
            var repository = new ProductRepository(context);
            Assert.True(await repository.ExistsAsync(product.Id));
            Assert.False(await repository.ExistsAsync(-1));
            Assert.True(await repository.ExistsBySkuAsync(product.Sku));
            Assert.False(await repository.ExistsBySkuAsync("NOPE-" + product.Sku));

            var loaded = await repository.GetByIdAsync(product.Id);
            Assert.NotNull(loaded);
            loaded.Name = "Renamed";
            repository.Update(loaded);
            await new UnitOfWork(context).SaveChangesAsync();
        }

        await using var verify = fixture.CreateContext();
        Assert.Equal("Renamed", (await new ProductRepository(verify).GetByIdAsync(product.Id))!.Name);
    }

    [Fact]
    public async Task SaveChanges_TranslatesUniqueViolations_IntoConflicts()
    {
        var sku = NewSku();
        await InsertAsync(NewProduct(sku));

        await using var context = fixture.CreateContext();
        await new ProductRepository(context).AddAsync(NewProduct(sku));

        var error = await Assert.ThrowsAsync<ConflictException>(() => new UnitOfWork(context).SaveChangesAsync());
        Assert.Equal("Duplicate value", error.Title);
    }

    [Fact]
    public async Task SaveChanges_TranslatesCheckViolations_IntoConflicts()
    {
        await using var context = fixture.CreateContext();
        var product = NewProduct(NewSku());
        product.SalePrice = -1m;
        await new ProductRepository(context).AddAsync(product);

        var error = await Assert.ThrowsAsync<ConflictException>(() => new UnitOfWork(context).SaveChangesAsync());
        Assert.Equal("Business rule violation", error.Title);
        Assert.Contains("ck_products_sale_price", error.Message);
    }

    [Fact]
    public async Task SaveChanges_RethrowsOtherDatabaseErrors()
    {
        await using var context = fixture.CreateContext();
        await new Repository<ProductStock>(context).AddAsync(new ProductStock { Id = -42, UpdatedAt = Now });

        await Assert.ThrowsAsync<Microsoft.EntityFrameworkCore.DbUpdateException>(() => new UnitOfWork(context).SaveChangesAsync());
    }

    [Fact]
    public async Task ReadService_ProjectsStockAndCost()
    {
        var product = await InsertAsync(NewProduct(NewSku()), stock: 7, cost: 3.1234m);

        await using var context = fixture.CreateContext();
        var dto = await new ProductReadService(context).GetByIdAsync(product.Id);

        Assert.NotNull(dto);
        Assert.Equal(product.Sku, dto.Sku);
        Assert.Equal(7, dto.CurrentStock);
        Assert.Equal(3.1234m, dto.AverageCost);
        Assert.Null(await new ProductReadService(context).GetByIdAsync(-1));
    }

    [Fact]
    public async Task ReadService_ReturnsZeroStock_WhenTheBalanceIsMissing()
    {
        await using var context = fixture.CreateContext();
        var product = NewProduct(NewSku());
        await new ProductRepository(context).AddAsync(product);
        await new UnitOfWork(context).SaveChangesAsync();

        var dto = await new ProductReadService(context).GetByIdAsync(product.Id);

        Assert.Equal(0, dto!.CurrentStock);
        Assert.Equal(0m, dto.AverageCost);
    }

    [Fact]
    public async Task ReadService_FiltersBySkuOrNameIgnoringCase_AndByStatus()
    {
        var marker = Guid.NewGuid().ToString("N")[..8];
        var active = await InsertAsync(NewProduct(NewSku(), $"Mouse {marker}"));
        var inactive = await InsertAsync(NewProduct(NewSku(), $"Keyboard {marker}", isActive: false));

        await using var context = fixture.CreateContext();
        var service = new ProductReadService(context);

        var byName = await service.SearchAsync(marker.ToUpperInvariant(), null);
        Assert.Equal(2, byName.Count);

        var bySku = await service.SearchAsync(active.Sku.ToLowerInvariant(), null);
        Assert.Equal(active.Id, Assert.Single(bySku).Id);

        Assert.Equal(inactive.Id, Assert.Single(await service.SearchAsync(marker, false)).Id);
        Assert.Equal(active.Id, Assert.Single(await service.SearchAsync(marker, true)).Id);

        var all = await service.SearchAsync(null, null);
        Assert.Contains(all, dto => dto.Id == active.Id);
        Assert.Contains(all, dto => dto.Id == inactive.Id);
        Assert.Contains(await service.SearchAsync("   ", null), dto => dto.Id == active.Id);
    }
}
