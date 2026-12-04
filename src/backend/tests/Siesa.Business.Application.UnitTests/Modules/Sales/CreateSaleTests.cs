using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Application.Common.Exceptions;
using Siesa.Business.Application.Modules.Catalog.Contracts;
using Siesa.Business.Application.Modules.Inventory.Contracts;
using Siesa.Business.Application.Modules.Sales;
using Siesa.Business.Domain.Common;
using Siesa.Business.Domain.Inventory;
using Siesa.Business.Domain.Sales;

namespace Siesa.Business.Application.UnitTests.Modules.Sales;

public sealed class CreateSaleTests
{
    private readonly ICatalogLookup _catalog = Substitute.For<ICatalogLookup>();
    private readonly IInventoryService _inventory = Substitute.For<IInventoryService>();
    private readonly IRepository<Sale> _sales = Substitute.For<IRepository<Sale>>();
    private readonly ISaleReadService _readService = Substitute.For<ISaleReadService>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    private CreateSaleHandler Handler => new(_catalog, _inventory, _sales, _readService, _unitOfWork, new FixedClock());

    private static SaleDto Dto(long id) =>
        new(id, SaleNumbers.Format(id), 1, "Jane", DocumentStatus.Confirmed, 0m, FixedClock.Now, null, null, []);

    [Fact]
    public async Task Handle_FreezesPriceAndCost_AndIssuesTheStock()
    {
        // HU-08.1: 3 units at 200.00 with an average cost of 120.00.
        _catalog.GetActiveProductsAsync(Arg.Any<IReadOnlyCollection<long>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<long, ProductSnapshot> { [3] = new(3, "LAP-1", "Laptop", 200m), [4] = new(4, "MOU-1", "Mouse", 0.335m) });
        Sale? added = null;
        await _sales.AddAsync(Arg.Do<Sale>(sale => { added = sale; sale.Id = 9; }), Arg.Any<CancellationToken>());
        _inventory.IssueAsync(StockMovementType.SaleOut, StockSource.Sale(9), Arg.Any<IReadOnlyCollection<StockIssue>>(), Arg.Any<CancellationToken>())
            .Returns([new StockMovementResult(3, 3, 120m, 7, 120m), new StockMovementResult(4, 3, 0.1234m, 1, 0.1234m)]);
        _readService.GetByIdAsync(9, Arg.Any<CancellationToken>()).Returns(Dto(9));

        var result = await Handler.HandleAsync(
            new CreateSaleCommand(1, [new CreateSaleLine(3, 3), new CreateSaleLine(4, 3)]), CancellationToken.None);

        Assert.Equal("SAL-000009", result.Number);
        Assert.NotNull(added);
        Assert.Equal(DocumentStatus.Confirmed, added.Status);
        Assert.Equal([200m, 0.335m], added.Lines.Select(line => line.UnitPrice));
        Assert.Equal([120m, 0.1234m], added.Lines.Select(line => line.UnitCostSnapshot));
        Assert.Equal([600m, 1.01m], added.Lines.Select(line => line.LineTotal));
        Assert.Equal(601.01m, added.TotalAmount);
        await _catalog.Received(1).EnsureActiveCustomerAsync(1, Arg.Any<CancellationToken>());
        await _inventory.Received(1).IssueAsync(
            StockMovementType.SaleOut,
            StockSource.Sale(9),
            Arg.Is<IReadOnlyCollection<StockIssue>>(issues => issues.SequenceEqual(new[] { new StockIssue(3, 3, null, "LAP-1"), new StockIssue(4, 3, null, "MOU-1") })),
            Arg.Any<CancellationToken>());
        _sales.Received(1).Update(added);
        await _unitOfWork.Received(2).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_PropagatesTheInsufficientStockConflict()
    {
        _catalog.GetActiveProductsAsync(Arg.Any<IReadOnlyCollection<long>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<long, ProductSnapshot> { [3] = new(3, "LAP-1", "Laptop", 200m) });
        _inventory.IssueAsync(Arg.Any<StockMovementType>(), Arg.Any<StockSource>(), Arg.Any<IReadOnlyCollection<StockIssue>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ConflictException("Insufficient stock", "x"));

        await Assert.ThrowsAsync<ConflictException>(
            () => Handler.HandleAsync(new CreateSaleCommand(1, [new CreateSaleLine(3, 30)]), CancellationToken.None));

        _sales.DidNotReceiveWithAnyArgs().Update(default!);
    }

    [Fact]
    public async Task Handle_StopsBeforeWriting_WhenTheCustomerIsInactive()
    {
        _catalog.EnsureActiveCustomerAsync(1, Arg.Any<CancellationToken>()).ThrowsAsync(new BusinessRuleException("Inactive customer", "x"));

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => Handler.HandleAsync(new CreateSaleCommand(1, [new CreateSaleLine(3, 1)]), CancellationToken.None));

        await _sales.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task GetById_ReturnsTheSale_OrThrows404()
    {
        _readService.GetByIdAsync(9, Arg.Any<CancellationToken>()).Returns(Dto(9));
        var handler = new GetSaleByIdHandler(_readService);

        Assert.Equal(9, (await handler.HandleAsync(new GetSaleByIdQuery(9), CancellationToken.None)).Id);
        await Assert.ThrowsAsync<NotFoundException>(() => handler.HandleAsync(new GetSaleByIdQuery(10), CancellationToken.None));
    }

    [Fact]
    public void Validator_AcceptsAValidSale()
        => Assert.True(new CreateSaleValidator().Validate(new CreateSaleCommand(1, [new CreateSaleLine(1, 1)])).IsValid);

    [Fact]
    public void Validator_RejectsMissingDataAndInvalidLines()
    {
        Assert.Equal(["CustomerId", "Lines"], new CreateSaleValidator().Validate(new CreateSaleCommand(0, []))
            .Errors.Select(error => error.PropertyName));
        Assert.False(new CreateSaleValidator().Validate(new CreateSaleCommand(1, null!)).IsValid);

        var errors = new CreateSaleValidator().Validate(new CreateSaleCommand(1, [new CreateSaleLine(0, 0)]))
            .Errors.Select(error => $"{error.PropertyName}: {error.ErrorMessage}");
        Assert.Equal(["Lines[0].ProductId: Product is required.", "Lines[0].Quantity: Quantity must be greater than 0."], errors);
    }

    [Fact]
    public void Validator_RejectsTheSameProductInSeveralLines()
        => Assert.Equal("Product '5' appears more than once in the sale.", Assert.Single(new CreateSaleValidator()
            .Validate(new CreateSaleCommand(1, [new CreateSaleLine(5, 1), new CreateSaleLine(5, 2)])).Errors).ErrorMessage);
}
