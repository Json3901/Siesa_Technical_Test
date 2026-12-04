using NSubstitute;
using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Application.Common.Exceptions;
using Siesa.Business.Application.Modules.Inventory.Contracts;
using Siesa.Business.Application.Modules.Inventory.Services;
using Siesa.Business.Domain.Inventory;

namespace Siesa.Business.Application.UnitTests.Modules.Inventory;

public sealed class InventoryServiceTests
{
    private readonly IProductStockRepository _stocks = Substitute.For<IProductStockRepository>();
    private readonly IRepository<StockMovement> _movements = Substitute.For<IRepository<StockMovement>>();
    private readonly List<StockMovement> _recorded = [];

    public InventoryServiceTests()
        => _movements.AddAsync(Arg.Do<StockMovement>(_recorded.Add), Arg.Any<CancellationToken>()).Returns(Task.CompletedTask);

    private InventoryService Service => new(_stocks, _movements, new FixedClock());

    private void GivenStocks(params ProductStock[] stocks)
        => _stocks.GetForUpdateAsync(Arg.Any<IReadOnlyCollection<long>>(), Arg.Any<CancellationToken>()).Returns(stocks);

    [Fact]
    public async Task InitializeStock_AddsAZeroBalanceForTheProduct()
    {
        await Service.InitializeStockAsync(5);

        await _stocks.Received(1).AddAsync(
            Arg.Is<ProductStock>(stock => stock.Id == 5 && stock.CurrentStock == 0 && stock.AverageCost == 0m && stock.UpdatedAt == FixedClock.Now),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Receive_AddsStock_RecalculatesTheAverageCost_AndRecordsTheMovement()
    {
        // HU-06.1: 10 units at 100.00 + 10 units at 140.00 = 20 units at 120.00 (RN-05).
        var stock = new ProductStock { Id = 3, CurrentStock = 10, AverageCost = 100m };
        GivenStocks(stock);

        var results = await Service.ReceiveAsync(StockMovementType.PurchaseIn, StockSource.Purchase(4), [new StockReceipt(3, 10, 140m)]);

        Assert.Equal(20, stock.CurrentStock);
        Assert.Equal(120m, stock.AverageCost);
        Assert.Equal(FixedClock.Now, stock.UpdatedAt);
        _stocks.Received(1).Update(stock);
        var movement = Assert.Single(_recorded);
        Assert.Equal(StockMovementType.PurchaseIn, movement.MovementType);
        Assert.Equal((3, 10, 140m, 20, 120m), (movement.ProductId, movement.Quantity, movement.UnitCost, movement.BalanceAfter, movement.AverageCostAfter));
        Assert.Equal((4L, (long?)null, (long?)null), (movement.PurchaseId!.Value, movement.SaleId, movement.InventoryAdjustmentId));
        Assert.Equal(new StockMovementResult(3, 10, 140m, 20, 120m), Assert.Single(results));
    }

    [Fact]
    public async Task Receive_LocksEveryProductOfTheDocument()
    {
        GivenStocks(new ProductStock { Id = 1 }, new ProductStock { Id = 2 });

        await Service.ReceiveAsync(StockMovementType.AdjustmentIn, StockSource.Adjustment(9), [new StockReceipt(2, 1, 1m), new StockReceipt(1, 1, 1m)]);

        await _stocks.Received(1).GetForUpdateAsync(Arg.Is<IReadOnlyCollection<long>>(ids => ids.Order().SequenceEqual(new long[] { 1, 2 })), Arg.Any<CancellationToken>());
        Assert.All(_recorded, movement => Assert.Equal(9, movement.InventoryAdjustmentId));
    }

    [Theory]
    [InlineData(StockMovementType.SaleOut)]
    [InlineData(StockMovementType.PurchaseCancelOut)]
    [InlineData(StockMovementType.AdjustmentOut)]
    public async Task Receive_RejectsExitTypes(StockMovementType type)
        => await Assert.ThrowsAsync<ArgumentException>(() => Service.ReceiveAsync(type, StockSource.Purchase(1), [new StockReceipt(1, 1, 1m)]));

    [Fact]
    public async Task Receive_Throws404_WhenTheBalanceDoesNotExist()
    {
        GivenStocks();

        await Assert.ThrowsAsync<NotFoundException>(
            () => Service.ReceiveAsync(StockMovementType.PurchaseIn, StockSource.Purchase(1), [new StockReceipt(8, 1, 1m)]));
    }

    [Fact]
    public async Task Issue_RemovesStock_AtTheCurrentAverageCost_WithoutChangingIt()
    {
        // RN-12: exits never change the average cost.
        var stock = new ProductStock { Id = 3, CurrentStock = 20, AverageCost = 120.12345m };
        GivenStocks(stock);

        var results = await Service.IssueAsync(StockMovementType.SaleOut, StockSource.Sale(7), [new StockIssue(3, 5)]);

        Assert.Equal(15, stock.CurrentStock);
        Assert.Equal(120.12345m, stock.AverageCost);
        var movement = Assert.Single(_recorded);
        Assert.Equal((StockMovementType.SaleOut, 5, 120.1235m, 15, 7L), (movement.MovementType, movement.Quantity, movement.UnitCost, movement.BalanceAfter, movement.SaleId!.Value));
        Assert.Equal(120.1235m, Assert.Single(results).UnitCost);
    }

    [Fact]
    public async Task Issue_UsesTheGivenUnitCost_WhenProvided()
    {
        // A cancelled purchase leaves at its original cost (RN-11).
        GivenStocks(new ProductStock { Id = 3, CurrentStock = 20, AverageCost = 120m });

        await Service.IssueAsync(StockMovementType.PurchaseCancelOut, StockSource.Purchase(4), [new StockIssue(3, 10, 140m)]);

        Assert.Equal(140m, Assert.Single(_recorded).UnitCost);
    }

    [Fact]
    public async Task Issue_AllowsTakingTheWholeStock()
    {
        var stock = new ProductStock { Id = 3, CurrentStock = 2, AverageCost = 1m };
        GivenStocks(stock);

        await Service.IssueAsync(StockMovementType.AdjustmentOut, StockSource.Adjustment(1), [new StockIssue(3, 2)]);

        Assert.Equal(0, stock.CurrentStock);
    }

    [Fact]
    public async Task Issue_Throws409_AndChangesNothing_WhenAnyLineLacksStock()
    {
        // RN-03: never negative; the whole document is rejected.
        var enough = new ProductStock { Id = 1, CurrentStock = 10 };
        var short_ = new ProductStock { Id = 2, CurrentStock = 1 };
        GivenStocks(enough, short_, new ProductStock { Id = 3, CurrentStock = 0 });

        var error = await Assert.ThrowsAsync<ConflictException>(() => Service.IssueAsync(
            StockMovementType.SaleOut, StockSource.Sale(1), [new StockIssue(1, 5), new StockIssue(2, 3, Label: "MOU-1"), new StockIssue(3, 9)]));

        Assert.Equal("Insufficient stock", error.Title);
        Assert.Equal("Insufficient stock for product 'MOU-1' (available 1, requested 3); product '3' (available 0, requested 9).", error.Message);
        Assert.Equal(10, enough.CurrentStock);
        Assert.Empty(_recorded);
    }

    [Theory]
    [InlineData(StockMovementType.PurchaseIn)]
    [InlineData(StockMovementType.SaleCancelIn)]
    [InlineData(StockMovementType.AdjustmentIn)]
    public async Task Issue_RejectsEntryTypes(StockMovementType type)
        => await Assert.ThrowsAsync<ArgumentException>(() => Service.IssueAsync(type, StockSource.Sale(1), [new StockIssue(1, 1)]));

    [Theory]
    [InlineData(10, 100, 10, 140, 120)]
    [InlineData(0, 0, 5, 33.33, 33.33)]
    [InlineData(3, 10, 0, 99, 10)]
    [InlineData(3, 1, 3, 2, 1.5)]
    [InlineData(1, 0, 2, 1, 0.6667)] // 2/3 rounded to 4 decimals, away from zero
    [InlineData(0, 5, 0, 7, 5)] // nothing in stock and nothing incoming: keep the current cost
    public void WeightedAverageCost_FollowsRn05(int stock, decimal average, int quantity, decimal cost, decimal expected)
        => Assert.Equal(expected, WeightedAverageCostCalculator.Calculate(stock, average, quantity, cost));

    [Fact]
    public void StockSource_SetsExactlyOneDocument()
    {
        Assert.Equal(new StockSource(1, null, null), StockSource.Purchase(1));
        Assert.Equal(new StockSource(null, 2, null), StockSource.Sale(2));
        Assert.Equal(new StockSource(null, null, 3), StockSource.Adjustment(3));
    }
}
