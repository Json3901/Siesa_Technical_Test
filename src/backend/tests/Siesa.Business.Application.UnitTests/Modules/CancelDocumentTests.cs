using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Application.Common.Exceptions;
using Siesa.Business.Application.Modules.Catalog.Contracts;
using Siesa.Business.Application.Modules.Inventory.Contracts;
using Siesa.Business.Application.Modules.Purchasing;
using Siesa.Business.Application.Modules.Sales;
using Siesa.Business.Domain.Common;
using Siesa.Business.Domain.Inventory;
using Siesa.Business.Domain.Purchasing;
using Siesa.Business.Domain.Sales;

namespace Siesa.Business.Application.UnitTests.Modules;

public sealed class CancelPurchaseTests
{
    private readonly IPurchaseRepository _purchases = Substitute.For<IPurchaseRepository>();
    private readonly ICatalogLookup _catalog = Substitute.For<ICatalogLookup>();
    private readonly IInventoryService _inventory = Substitute.For<IInventoryService>();
    private readonly IPurchaseReadService _readService = Substitute.For<IPurchaseReadService>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    private CancelPurchaseHandler Handler => new(_purchases, _catalog, _inventory, _readService, _unitOfWork, new FixedClock());

    private Purchase GivenPurchase(DocumentStatus status = DocumentStatus.Confirmed)
    {
        var purchase = new Purchase
        {
            Id = 4, Status = status, Lines = [new PurchaseLine { ProductId = 3, Quantity = 10, UnitCost = 140m }],
        };
        _purchases.GetForUpdateAsync(4, Arg.Any<CancellationToken>()).Returns(purchase);
        _catalog.GetSkusAsync(Arg.Any<IReadOnlyCollection<long>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<long, string> { [3] = "LAP-1" });
        return purchase;
    }

    [Fact]
    public async Task Handle_TakesTheUnitsOutAtTheOriginalCost_AndCancelsThePurchase()
    {
        // HU-07.1
        var purchase = GivenPurchase();
        _readService.GetByIdAsync(4, Arg.Any<CancellationToken>())
            .Returns(new PurchaseDto(4, "PUR-000004", 1, "ACME", DocumentStatus.Cancelled, 1400m, FixedClock.Now, FixedClock.Now, "Wrong supplier", []));

        var result = await Handler.HandleAsync(new CancelPurchaseCommand(4, "  Wrong supplier "), CancellationToken.None);

        Assert.Equal(DocumentStatus.Cancelled, result.Status);
        Assert.Equal((DocumentStatus.Cancelled, FixedClock.Now, "Wrong supplier"), (purchase.Status, purchase.CancelledAt, purchase.CancellationReason));
        await _inventory.Received(1).IssueAsync(
            StockMovementType.PurchaseCancelOut,
            StockSource.Purchase(4),
            Arg.Is<IReadOnlyCollection<StockIssue>>(issues => issues.SequenceEqual(new[] { new StockIssue(3, 10, 140m, "LAP-1") })),
            Arg.Any<CancellationToken>());
        _purchases.Received(1).Update(purchase);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_ExplainsWhyTheStockCannotBeReversed()
    {
        // HU-07.2
        GivenPurchase();
        _inventory.IssueAsync(Arg.Any<StockMovementType>(), Arg.Any<StockSource>(), Arg.Any<IReadOnlyCollection<StockIssue>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ConflictException("Insufficient stock", "Insufficient stock for product 'LAP-1' (available 4, requested 10)."));

        var error = await Assert.ThrowsAsync<ConflictException>(() => Handler.HandleAsync(new CancelPurchaseCommand(4, "x"), CancellationToken.None));

        Assert.Equal("Cannot cancel purchase: insufficient stock to reverse product 'LAP-1' (available 4, requested 10).", error.Message);
        _purchases.DidNotReceiveWithAnyArgs().Update(default!);
    }

    [Fact]
    public async Task Handle_LetsOtherConflictsThrough()
    {
        GivenPurchase();
        var original = new ConflictException("Duplicate value", "Something else.");
        _inventory.IssueAsync(Arg.Any<StockMovementType>(), Arg.Any<StockSource>(), Arg.Any<IReadOnlyCollection<StockIssue>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(original);

        Assert.Same(original, await Assert.ThrowsAsync<ConflictException>(() => Handler.HandleAsync(new CancelPurchaseCommand(4, "x"), CancellationToken.None)));
    }

    [Fact]
    public async Task Handle_Rejects_AnAlreadyCancelledOrMissingPurchase()
    {
        // HU-07.3
        GivenPurchase(DocumentStatus.Cancelled);

        var error = await Assert.ThrowsAsync<ConflictException>(() => Handler.HandleAsync(new CancelPurchaseCommand(4, "x"), CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() => Handler.HandleAsync(new CancelPurchaseCommand(5, "x"), CancellationToken.None));

        Assert.Equal("Purchase 'PUR-000004' is already cancelled.", error.Message);
        await _inventory.DidNotReceiveWithAnyArgs().IssueAsync(default, default!, default!, default);
    }

    [Theory]
    [InlineData("", "Reason is required.")]
    [InlineData("   ", "Reason is required.")]
    [InlineData(null, "Reason is required.")]
    public void Validator_RequiresAReason(string? reason, string message)
        => Assert.Equal(message, Assert.Single(new CancelPurchaseValidator().Validate(new CancelPurchaseCommand(1, reason!)).Errors).ErrorMessage);

    [Fact]
    public void Validator_LimitsTheReasonLength()
    {
        Assert.True(new CancelPurchaseValidator().Validate(new CancelPurchaseCommand(1, new string('a', 500))).IsValid);
        Assert.Equal("Reason must be at most 500 characters.",
            Assert.Single(new CancelPurchaseValidator().Validate(new CancelPurchaseCommand(1, new string('a', 501))).Errors).ErrorMessage);
    }
}

public sealed class CancelSaleTests
{
    private readonly ISaleRepository _sales = Substitute.For<ISaleRepository>();
    private readonly IInventoryService _inventory = Substitute.For<IInventoryService>();
    private readonly ISaleReadService _readService = Substitute.For<ISaleReadService>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    private CancelSaleHandler Handler => new(_sales, _inventory, _readService, _unitOfWork, new FixedClock());

    private Sale GivenSale(DocumentStatus status = DocumentStatus.Confirmed)
    {
        var sale = new Sale { Id = 9, Status = status, Lines = [new SaleLine { ProductId = 3, Quantity = 3, UnitPrice = 200m, UnitCostSnapshot = 120m }] };
        _sales.GetForUpdateAsync(9, Arg.Any<CancellationToken>()).Returns(sale);
        return sale;
    }

    [Fact]
    public async Task Handle_ReturnsTheUnitsAtTheFrozenCost_AndCancelsTheSale()
    {
        // HU-09.1
        var sale = GivenSale();
        _readService.GetByIdAsync(9, Arg.Any<CancellationToken>())
            .Returns(new SaleDto(9, "SAL-000009", 1, "Jane", DocumentStatus.Cancelled, 600m, FixedClock.Now, FixedClock.Now, "Returned", []));

        var result = await Handler.HandleAsync(new CancelSaleCommand(9, " Returned "), CancellationToken.None);

        Assert.Equal("SAL-000009", result.Number);
        Assert.Equal((DocumentStatus.Cancelled, FixedClock.Now, "Returned"), (sale.Status, sale.CancelledAt, sale.CancellationReason));
        await _inventory.Received(1).ReceiveAsync(
            StockMovementType.SaleCancelIn,
            StockSource.Sale(9),
            Arg.Is<IReadOnlyCollection<StockReceipt>>(receipts => receipts.SequenceEqual(new[] { new StockReceipt(3, 3, 120m) })),
            Arg.Any<CancellationToken>());
        _sales.Received(1).Update(sale);
    }

    [Fact]
    public async Task Handle_Rejects_AnAlreadyCancelledOrMissingSale()
    {
        // HU-09.2
        GivenSale(DocumentStatus.Cancelled);

        var error = await Assert.ThrowsAsync<ConflictException>(() => Handler.HandleAsync(new CancelSaleCommand(9, "x"), CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() => Handler.HandleAsync(new CancelSaleCommand(1, "x"), CancellationToken.None));

        Assert.Equal("Sale 'SAL-000009' is already cancelled.", error.Message);
        await _inventory.DidNotReceiveWithAnyArgs().ReceiveAsync(default, default!, default!, default);
    }

    [Fact]
    public void Validator_RequiresAReason()
    {
        Assert.False(new CancelSaleValidator().Validate(new CancelSaleCommand(1, " ")).IsValid);
        Assert.True(new CancelSaleValidator().Validate(new CancelSaleCommand(1, "Returned")).IsValid);
    }
}
