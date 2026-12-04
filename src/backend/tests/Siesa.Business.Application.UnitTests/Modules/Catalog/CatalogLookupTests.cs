using NSubstitute;
using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Application.Common.Exceptions;
using Siesa.Business.Application.Modules.Catalog.Products;
using Siesa.Business.Application.Modules.Catalog.Services;
using Siesa.Business.Domain.Catalog;

namespace Siesa.Business.Application.UnitTests.Modules.Catalog;

public sealed class CatalogLookupTests
{
    private readonly IProductRepository _products = Substitute.For<IProductRepository>();
    private readonly IRepository<Supplier> _suppliers = Substitute.For<IRepository<Supplier>>();
    private readonly IRepository<Customer> _customers = Substitute.For<IRepository<Customer>>();

    private CatalogLookup Lookup => new(_products, _suppliers, _customers);

    private void GivenProducts(params Product[] products)
        => _products.GetByIdsAsync(Arg.Any<IReadOnlyCollection<long>>(), Arg.Any<CancellationToken>()).Returns(products);

    [Fact]
    public async Task GetActiveProducts_ReturnsSnapshotsById()
    {
        GivenProducts(
            new Product { Id = 1, Sku = "A", Name = "Alpha", SalePrice = 10m, IsActive = true },
            new Product { Id = 2, Sku = "B", Name = "Beta", SalePrice = 20m, IsActive = true });

        var result = await Lookup.GetActiveProductsAsync([1, 2]);

        Assert.Equal(2, result.Count);
        Assert.Equal("Beta", result[2].Name);
        Assert.Equal(10m, result[1].SalePrice);
    }

    [Fact]
    public async Task GetSkus_IncludesInactiveProducts()
    {
        GivenProducts(new Product { Id = 1, Sku = "A", IsActive = false }, new Product { Id = 2, Sku = "B", IsActive = true });

        var skus = await Lookup.GetSkusAsync([1, 2]);

        Assert.Equal(("A", "B"), (skus[1], skus[2]));
    }

    [Fact]
    public async Task GetActiveProducts_Throws404_WhenAProductDoesNotExist()
    {
        GivenProducts(new Product { Id = 1, Sku = "A", IsActive = true });

        var error = await Assert.ThrowsAsync<NotFoundException>(() => Lookup.GetActiveProductsAsync([1, 7]));

        Assert.Contains("Product '7'", error.Message);
    }

    [Fact]
    public async Task GetActiveProducts_Throws422_WhenAProductIsInactive()
    {
        GivenProducts(new Product { Id = 1, Sku = "OLD-1", IsActive = false });

        var error = await Assert.ThrowsAsync<BusinessRuleException>(() => Lookup.GetActiveProductsAsync([1]));

        Assert.Equal("Inactive product", error.Title);
        Assert.Contains("OLD-1", error.Message);
    }

    [Fact]
    public async Task EnsureActivePartners_PassForActiveOnes()
    {
        _suppliers.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(new Supplier { Id = 1, IsActive = true });
        _customers.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(new Customer { Id = 1, IsActive = true });

        await Lookup.EnsureActiveSupplierAsync(1);
        await Lookup.EnsureActiveCustomerAsync(1);
    }

    [Fact]
    public async Task EnsureActivePartners_Throw404Or422()
    {
        _suppliers.GetByIdAsync(2, Arg.Any<CancellationToken>()).Returns(new Supplier { Id = 2, Name = "Old Co", IsActive = false });

        var inactive = await Assert.ThrowsAsync<BusinessRuleException>(() => Lookup.EnsureActiveSupplierAsync(2));
        Assert.Equal("Inactive supplier", inactive.Title);
        Assert.Contains("Old Co", inactive.Message);

        var missing = await Assert.ThrowsAsync<NotFoundException>(() => Lookup.EnsureActiveCustomerAsync(3));
        Assert.Contains("Customer '3'", missing.Message);
    }
}
