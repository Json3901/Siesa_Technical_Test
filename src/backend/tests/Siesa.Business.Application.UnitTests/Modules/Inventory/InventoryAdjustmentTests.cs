using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Application.Common.Exceptions;
using Siesa.Business.Application.Modules.Catalog.Contracts;
using Siesa.Business.Application.Modules.Inventory.Adjustments;
using Siesa.Business.Application.Modules.Inventory.Contracts;
using Siesa.Business.Domain.Inventory;

namespace Siesa.Business.Application.UnitTests.Modules.Inventory;

public sealed class InventoryAdjustmentTests
{
    private readonly ICatalogLookup _catalog = Substitute.For<ICatalogLookup>();
    private readonly IInventoryService _inventory = Substitute.For<IInventoryService>();
    private readonly IRepository<InventoryAdjustment> _adjustments = Substitute.For<IRepository<InventoryAdjustment>>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private InventoryAdjustment? _added;

    public InventoryAdjustmentTests()
    {
        _catalog.GetActiveProductsAsync(Arg.Any<IReadOnlyCollection<long>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<long, ProductSnapshot> { [3] = new(3, "LAP-1", "Laptop", 200m) });
        _adjustments.AddAsync(Arg.Do<InventoryAdjustment>(adjustment => { _added = adjustment; adjustment.Id = 2; }), Arg.Any<CancellationToken>());
    }

    private CreateInventoryAdjustmentHandler Handler => new(_catalog, _inventory, _adjustments, _unitOfWork, new FixedClock());

    [Fact]
    public async Task Entry_ReceivesAtTheGivenCost()
    {
        // HU-05.4: 8 at 40.00 plus 2 at 50.00 → 10 at 42.00.
        _inventory.ReceiveAsync(StockMovementType.AdjustmentIn, StockSource.Adjustment(2), Arg.Any<IReadOnlyCollection<StockReceipt>>(), Arg.Any<CancellationToken>())
            .Returns([new StockMovementResult(3, 2, 50m, 10, 42m)]);

        var result = await Handler.HandleAsync(
            new CreateInventoryAdjustmentCommand(3, AdjustmentType.In, 2, 50m, " Found in physical count "), CancellationToken.None);

        Assert.Equal(("ADJ-000002", "LAP-1", 10, 42m, 50m), (result.Number, result.Sku, result.BalanceAfter, result.AverageCostAfter, result.UnitCost));
        Assert.Equal(("Found in physical count", FixedClock.Now), (result.Reason, result.CreatedAt));
        await _inventory.Received(1).ReceiveAsync(
            StockMovementType.AdjustmentIn, StockSource.Adjustment(2),
            Arg.Is<IReadOnlyCollection<StockReceipt>>(receipts => receipts.SequenceEqual(new[] { new StockReceipt(3, 2, 50m) })),
            Arg.Any<CancellationToken>());
        _adjustments.Received(1).Update(_added!);
        await _unitOfWork.Received(2).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Exit_IssuesAtTheAverageCost_AndRecordsIt()
    {
        // HU-05.2: exit of 2 at the current average 40.00.
        _inventory.IssueAsync(StockMovementType.AdjustmentOut, StockSource.Adjustment(2), Arg.Any<IReadOnlyCollection<StockIssue>>(), Arg.Any<CancellationToken>())
            .Returns([new StockMovementResult(3, 2, 40m, 8, 40m)]);

        var result = await Handler.HandleAsync(new CreateInventoryAdjustmentCommand(3, AdjustmentType.Out, 2, null, "Damaged units"), CancellationToken.None);

        Assert.Equal((AdjustmentType.Out, 40m, 8), (result.Type, result.UnitCost, result.BalanceAfter));
        Assert.Equal(40m, _added!.UnitCost);
        await _inventory.Received(1).IssueAsync(
            StockMovementType.AdjustmentOut, StockSource.Adjustment(2),
            Arg.Is<IReadOnlyCollection<StockIssue>>(issues => issues.SequenceEqual(new[] { new StockIssue(3, 2, null, "LAP-1") })),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Exit_PropagatesInsufficientStock()
    {
        // HU-05.3
        _inventory.IssueAsync(Arg.Any<StockMovementType>(), Arg.Any<StockSource>(), Arg.Any<IReadOnlyCollection<StockIssue>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new ConflictException("Insufficient stock", "x"));

        await Assert.ThrowsAsync<ConflictException>(
            () => Handler.HandleAsync(new CreateInventoryAdjustmentCommand(3, AdjustmentType.Out, 5, null, "Lost"), CancellationToken.None));
        _adjustments.DidNotReceiveWithAnyArgs().Update(default!);
    }

    [Fact]
    public void Validator_AcceptsValidEntriesAndExits()
    {
        var validator = new CreateInventoryAdjustmentValidator();
        Assert.True(validator.Validate(new CreateInventoryAdjustmentCommand(1, AdjustmentType.In, 20, 40m, "Initial stock count")).IsValid);
        Assert.True(validator.Validate(new CreateInventoryAdjustmentCommand(1, AdjustmentType.In, 1, 0m, "Gift")).IsValid);
        Assert.True(validator.Validate(new CreateInventoryAdjustmentCommand(1, AdjustmentType.Out, 2, null, "Damaged units")).IsValid);
    }

    [Theory]
    [InlineData(0, AdjustmentType.In, 1, 1.0, "r", "ProductId")]
    [InlineData(1, (AdjustmentType)7, 1, null, "r", "Type")]
    [InlineData(1, AdjustmentType.In, 0, 1.0, "r", "Quantity")]
    [InlineData(1, AdjustmentType.In, 1, null, "r", "UnitCost")]
    [InlineData(1, AdjustmentType.In, 1, -1.0, "r", "UnitCost")]
    [InlineData(1, AdjustmentType.In, 1, 1.234, "r", "UnitCost")]
    [InlineData(1, AdjustmentType.Out, 1, 1.0, "r", "UnitCost")]
    [InlineData(1, AdjustmentType.Out, 1, null, "", "Reason")]
    public void Validator_RejectsEachInvalidField(long productId, AdjustmentType type, int quantity, double? unitCost, string reason, string field)
    {
        var errors = new CreateInventoryAdjustmentValidator()
            .Validate(new CreateInventoryAdjustmentCommand(productId, type, quantity, (decimal?)unitCost, reason)).Errors;

        Assert.Equal(field, Assert.Single(errors).PropertyName);
    }
}
