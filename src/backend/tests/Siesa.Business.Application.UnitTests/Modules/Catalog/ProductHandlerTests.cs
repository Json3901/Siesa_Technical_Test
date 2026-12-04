using NSubstitute;
using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Application.Common.Exceptions;
using Siesa.Business.Application.Modules.Catalog.Products;
using Siesa.Business.Application.Modules.Inventory.Contracts;
using Siesa.Business.Domain.Catalog;

namespace Siesa.Business.Application.UnitTests.Modules.Catalog;

public sealed class ProductHandlerTests
{
    private readonly IProductRepository _products = Substitute.For<IProductRepository>();
    private readonly IProductReadService _readService = Substitute.For<IProductReadService>();
    private readonly IInventoryService _inventory = Substitute.For<IInventoryService>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly FixedClock _clock = new();

    private static ProductDto Dto(long id = 1, string sku = "SKU-1") =>
        new(id, sku, "Name", 10m, 2, true, 0, 0m, FixedClock.Now, FixedClock.Now);

    [Fact]
    public async Task Create_NormalizesSku_InitializesStock_AndReturnsTheProduct()
    {
        Product? added = null;
        await _products.AddAsync(Arg.Do<Product>(product => { added = product; product.Id = 9; }), Arg.Any<CancellationToken>());
        _readService.GetByIdAsync(9, Arg.Any<CancellationToken>()).Returns(Dto(9, "AB-1"));
        var handler = new CreateProductHandler(_products, _readService, _inventory, _unitOfWork, _clock);

        var result = await handler.HandleAsync(new CreateProductCommand("  ab-1 ", "  Laptop ", 5m, 3), CancellationToken.None);

        Assert.Equal(9, result.Id);
        Assert.NotNull(added);
        Assert.Equal("AB-1", added.Sku);
        Assert.Equal("Laptop", added.Name);
        Assert.True(added.IsActive);
        Assert.Equal(FixedClock.Now, added.CreatedAt);
        Assert.Equal(FixedClock.Now, added.UpdatedAt);
        await _products.Received(1).ExistsBySkuAsync("AB-1", Arg.Any<CancellationToken>());
        await _inventory.Received(1).InitializeStockAsync(9, Arg.Any<CancellationToken>());
        await _unitOfWork.Received(2).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_ThrowsConflict_WhenTheSkuAlreadyExists()
    {
        _products.ExistsBySkuAsync("AB-1", Arg.Any<CancellationToken>()).Returns(true);
        var handler = new CreateProductHandler(_products, _readService, _inventory, _unitOfWork, _clock);

        var error = await Assert.ThrowsAsync<ConflictException>(
            () => handler.HandleAsync(new CreateProductCommand("ab-1", "Laptop", 5m, 3), CancellationToken.None));

        Assert.Contains("AB-1", error.Message);
        await _products.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task Update_ChangesEditableFieldsOnly()
    {
        var product = new Product { Id = 4, Sku = "KEEP", Name = "Old", SalePrice = 1m, MinStockThreshold = 1, IsActive = false };
        _products.GetByIdAsync(4, Arg.Any<CancellationToken>()).Returns(product);
        _readService.GetByIdAsync(4, Arg.Any<CancellationToken>()).Returns(Dto(4, "KEEP"));
        var handler = new UpdateProductHandler(_products, _readService, _unitOfWork, _clock);

        var result = await handler.HandleAsync(new UpdateProductCommand(4, " New ", 7m, 5), CancellationToken.None);

        Assert.Equal(4, result.Id);
        Assert.Equal("KEEP", product.Sku);
        Assert.Equal("New", product.Name);
        Assert.Equal(7m, product.SalePrice);
        Assert.Equal(5, product.MinStockThreshold);
        Assert.False(product.IsActive);
        Assert.Equal(FixedClock.Now, product.UpdatedAt);
        _products.Received(1).Update(product);
    }

    [Fact]
    public async Task Update_ThrowsNotFound_WhenTheProductDoesNotExist()
    {
        var handler = new UpdateProductHandler(_products, _readService, _unitOfWork, _clock);

        await Assert.ThrowsAsync<NotFoundException>(
            () => handler.HandleAsync(new UpdateProductCommand(99, "X", 1m, 0), CancellationToken.None));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SetStatus_ChangesTheActiveFlag(bool isActive)
    {
        var product = new Product { Id = 4, IsActive = !isActive };
        _products.GetByIdAsync(4, Arg.Any<CancellationToken>()).Returns(product);
        var handler = new SetProductStatusHandler(_products, _clock);

        await handler.HandleAsync(new SetProductStatusCommand(4, isActive), CancellationToken.None);

        Assert.Equal(isActive, product.IsActive);
        Assert.Equal(FixedClock.Now, product.UpdatedAt);
        _products.Received(1).Update(product);
    }

    [Fact]
    public async Task SetStatus_ThrowsNotFound_WhenTheProductDoesNotExist()
    {
        var handler = new SetProductStatusHandler(_products, _clock);

        await Assert.ThrowsAsync<NotFoundException>(
            () => handler.HandleAsync(new SetProductStatusCommand(99, false), CancellationToken.None));
    }

    [Fact]
    public async Task GetProducts_TrimsTheSearchText()
    {
        IReadOnlyList<ProductDto> expected = [Dto()];
        _readService.SearchAsync("lap", true, Arg.Any<CancellationToken>()).Returns(expected);

        var result = await new GetProductsHandler(_readService).HandleAsync(new GetProductsQuery("  lap ", true), CancellationToken.None);

        Assert.Same(expected, result);
    }

    [Fact]
    public async Task GetProducts_AllowsNoFilters()
    {
        IReadOnlyList<ProductDto> expected = [];
        _readService.SearchAsync(null, null, Arg.Any<CancellationToken>()).Returns(expected);

        var result = await new GetProductsHandler(_readService).HandleAsync(new GetProductsQuery(null, null), CancellationToken.None);

        Assert.Same(expected, result);
    }

    [Fact]
    public async Task GetProductById_ReturnsTheProduct_OrThrowsNotFound()
    {
        _readService.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(Dto());
        var handler = new GetProductByIdHandler(_readService);

        Assert.Equal(1, (await handler.HandleAsync(new GetProductByIdQuery(1), CancellationToken.None)).Id);
        await Assert.ThrowsAsync<NotFoundException>(() => handler.HandleAsync(new GetProductByIdQuery(2), CancellationToken.None));
    }

    [Fact]
    public void NormalizeSku_TrimsAndUpperCases()
        => Assert.Equal("AB-12", ProductRules.NormalizeSku("  ab-12  "));
}
