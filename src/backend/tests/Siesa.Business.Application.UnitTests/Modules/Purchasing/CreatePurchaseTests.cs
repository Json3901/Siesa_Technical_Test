using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Application.Common.Exceptions;
using Siesa.Business.Application.Modules.Catalog.Contracts;
using Siesa.Business.Application.Modules.Inventory.Contracts;
using Siesa.Business.Application.Modules.Purchasing;
using Siesa.Business.Domain.Common;
using Siesa.Business.Domain.Inventory;
using Siesa.Business.Domain.Purchasing;

namespace Siesa.Business.Application.UnitTests.Modules.Purchasing;

public sealed class CreatePurchaseTests
{
    private readonly ICatalogLookup _catalog = Substitute.For<ICatalogLookup>();
    private readonly IInventoryService _inventory = Substitute.For<IInventoryService>();
    private readonly IRepository<Purchase> _purchases = Substitute.For<IRepository<Purchase>>();
    private readonly IPurchaseReadService _readService = Substitute.For<IPurchaseReadService>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();

    private CreatePurchaseHandler Handler => new(_catalog, _inventory, _purchases, _readService, _unitOfWork, new FixedClock());

    private static PurchaseDto Dto(long id) =>
        new(id, PurchaseNumbers.Format(id), 1, "ACME", DocumentStatus.Confirmed, 0m, FixedClock.Now, null, null, []);

    [Fact]
    public async Task Handle_CreatesAConfirmedPurchase_AndReceivesTheStock()
    {
        Purchase? added = null;
        await _purchases.AddAsync(Arg.Do<Purchase>(purchase => { added = purchase; purchase.Id = 4; }), Arg.Any<CancellationToken>());
        _readService.GetByIdAsync(4, Arg.Any<CancellationToken>()).Returns(Dto(4));

        var result = await Handler.HandleAsync(
            new CreatePurchaseCommand(1, [new CreatePurchaseLine(3, 10, 140m), new CreatePurchaseLine(5, 3, 0.335m)]), CancellationToken.None);

        Assert.Equal("PUR-000004", result.Number);
        Assert.NotNull(added);
        Assert.Equal(DocumentStatus.Confirmed, added.Status);
        Assert.Equal(1, added.SupplierId);
        Assert.Equal(FixedClock.Now, added.CreatedAt);
        Assert.Equal([1400m, 1.01m], added.Lines.Select(line => line.LineTotal));
        Assert.Equal(1401.01m, added.TotalAmount);
        await _catalog.Received(1).EnsureActiveSupplierAsync(1, Arg.Any<CancellationToken>());
        await _catalog.Received(1).GetActiveProductsAsync(
            Arg.Is<IReadOnlyCollection<long>>(ids => ids.SequenceEqual(new long[] { 3, 5 })), Arg.Any<CancellationToken>());
        await _inventory.Received(1).ReceiveAsync(
            StockMovementType.PurchaseIn,
            StockSource.Purchase(4),
            Arg.Is<IReadOnlyCollection<StockReceipt>>(receipts => receipts.SequenceEqual(new[] { new StockReceipt(3, 10, 140m), new StockReceipt(5, 3, 0.335m) })),
            Arg.Any<CancellationToken>());
        await _unitOfWork.Received(2).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_DoesNotTouchStock_WhenTheSupplierIsInactive()
    {
        _catalog.EnsureActiveSupplierAsync(1, Arg.Any<CancellationToken>()).ThrowsAsync(new BusinessRuleException("Inactive supplier", "x"));

        await Assert.ThrowsAsync<BusinessRuleException>(
            () => Handler.HandleAsync(new CreatePurchaseCommand(1, [new CreatePurchaseLine(3, 1, 1m)]), CancellationToken.None));

        await _purchases.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
        await _inventory.DidNotReceiveWithAnyArgs().ReceiveAsync(default, default!, default!, default);
    }

    [Fact]
    public async Task Handle_DoesNotTouchStock_WhenAProductIsMissingOrInactive()
    {
        _catalog.GetActiveProductsAsync(Arg.Any<IReadOnlyCollection<long>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new NotFoundException("Product", 3));

        await Assert.ThrowsAsync<NotFoundException>(
            () => Handler.HandleAsync(new CreatePurchaseCommand(1, [new CreatePurchaseLine(3, 1, 1m)]), CancellationToken.None));

        await _purchases.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task GetById_ReturnsThePurchase_OrThrows404()
    {
        _readService.GetByIdAsync(4, Arg.Any<CancellationToken>()).Returns(Dto(4));
        var handler = new GetPurchaseByIdHandler(_readService);

        Assert.Equal(4, (await handler.HandleAsync(new GetPurchaseByIdQuery(4), CancellationToken.None)).Id);
        await Assert.ThrowsAsync<NotFoundException>(() => handler.HandleAsync(new GetPurchaseByIdQuery(5), CancellationToken.None));
    }

    [Fact]
    public void Validator_AcceptsAValidPurchase()
        => Assert.True(new CreatePurchaseValidator().Validate(
            new CreatePurchaseCommand(1, [new CreatePurchaseLine(1, 1, 0m), new CreatePurchaseLine(2, 3, 10.50m)])).IsValid);

    [Fact]
    public void Validator_RejectsAPurchaseWithoutLinesOrSupplier()
    {
        var result = new CreatePurchaseValidator().Validate(new CreatePurchaseCommand(0, []));

        Assert.Contains(result.Errors, error => error.PropertyName == "SupplierId");
        Assert.Contains(result.Errors, error => error.ErrorMessage == "The purchase must have at least one line.");
    }

    [Fact]
    public void Validator_PointsToTheInvalidLineAndField()
    {
        // HU-06.2
        var result = new CreatePurchaseValidator().Validate(new CreatePurchaseCommand(1,
        [
            new CreatePurchaseLine(1, 1, 1m),
            new CreatePurchaseLine(2, 0, -1m),
            new CreatePurchaseLine(0, 1, 1.234m),
        ]));

        var errors = result.Errors.Select(error => $"{error.PropertyName}: {error.ErrorMessage}").ToList();
        Assert.Contains("Lines[1].Quantity: Quantity must be greater than 0.", errors);
        Assert.Contains("Lines[1].UnitCost: Unit cost must be greater than or equal to 0.", errors);
        Assert.Contains("Lines[2].ProductId: Product is required.", errors);
        Assert.Contains("Lines[2].UnitCost: Unit cost can have at most 2 decimals.", errors);
    }

    [Fact]
    public void Validator_RejectsTheSameProductInSeveralLines()
    {
        // HU-06.3
        var result = new CreatePurchaseValidator().Validate(new CreatePurchaseCommand(1,
            [new CreatePurchaseLine(7, 5, 100m), new CreatePurchaseLine(7, 3, 120m)]));

        Assert.Equal("Product '7' appears more than once in the purchase.", Assert.Single(result.Errors).ErrorMessage);
    }

    [Fact]
    public void Validator_ToleratesANullLineList()
        => Assert.False(new CreatePurchaseValidator().Validate(new CreatePurchaseCommand(1, null!)).IsValid);
}
