using NSubstitute;
using Siesa.Business.Application.Common.Exceptions;
using Siesa.Business.Application.Modules.Inventory.Queries;
using Siesa.Business.Application.Modules.Purchasing;
using Siesa.Business.Application.Modules.Sales;
using Siesa.Business.Domain.Common;
using Siesa.Business.Domain.Inventory;

namespace Siesa.Business.Application.UnitTests.Modules.Inventory;

public sealed class InventoryQueryTests
{
    private readonly IInventoryReadService _readService = Substitute.For<IInventoryReadService>();

    [Fact]
    public async Task GetInventory_ComputesValueAndLowStock_AndFiltersLowStockOnly()
    {
        // HU-03.1: stock 3, average cost 50.00, minimum 5 → value 150.00 and low stock.
        _readService.SearchAsync("lap", Arg.Any<CancellationToken>()).Returns(
        [
            new InventoryStockRow(1, "LAP-1", "Laptop", true, 3, 50m, 5),
            new InventoryStockRow(2, "MOU-1", "Mouse", true, 7, 0.3333m, 5),
            new InventoryStockRow(3, "CAB-1", "Cable", false, 5, 1m, 5),
        ]);
        var handler = new GetInventoryHandler(_readService);

        var all = await handler.HandleAsync(new GetInventoryQuery("  lap ", false), CancellationToken.None);
        var low = await handler.HandleAsync(new GetInventoryQuery("lap", true), CancellationToken.None);

        Assert.Equal([150m, 2.33m, 5m], all.Select(item => item.InventoryValue));
        Assert.Equal([true, false, true], all.Select(item => item.LowStock));
        Assert.Equal(["LAP-1", "CAB-1"], low.Select(item => item.Sku));
    }

    [Fact]
    public async Task GetInventory_AcceptsAnEmptySearch()
    {
        _readService.SearchAsync(null, Arg.Any<CancellationToken>()).Returns([]);
        Assert.Empty(await new GetInventoryHandler(_readService).HandleAsync(new GetInventoryQuery(null, false), CancellationToken.None));
    }

    [Fact]
    public async Task GetStockMovements_LabelsEachMovementWithItsDocument()
    {
        var at = FixedClock.Now;
        _readService.GetMovementsAsync(3, Arg.Any<CancellationToken>()).Returns(
        [
            new StockMovement { Id = 1, ProductId = 3, MovementType = StockMovementType.AdjustmentIn, Quantity = 20, UnitCost = 40m, BalanceAfter = 20, AverageCostAfter = 40m, InventoryAdjustmentId = 2, CreatedAt = at },
            new StockMovement { Id = 2, ProductId = 3, MovementType = StockMovementType.PurchaseIn, Quantity = 10, UnitCost = 70m, BalanceAfter = 30, AverageCostAfter = 50m, PurchaseId = 4, CreatedAt = at },
            new StockMovement { Id = 3, ProductId = 3, MovementType = StockMovementType.SaleOut, Quantity = 5, UnitCost = 50m, BalanceAfter = 25, AverageCostAfter = 50m, SaleId = 9, CreatedAt = at },
        ]);

        var movements = await new GetStockMovementsHandler(_readService).HandleAsync(new GetStockMovementsQuery(3), CancellationToken.None);

        Assert.Equal(
            [(StockReferenceType.InventoryAdjustment, 2L, "ADJ-000002"), (StockReferenceType.Purchase, 4L, "PUR-000004"), (StockReferenceType.Sale, 9L, "SAL-000009")],
            movements.Select(movement => (movement.ReferenceType, movement.ReferenceId, movement.ReferenceNumber)));
        Assert.Equal([20, 30, 25], movements.Select(movement => movement.BalanceAfter));
        Assert.Equal((StockMovementType.PurchaseIn, 10, 70m, 50m, at), (movements[1].MovementType, movements[1].Quantity, movements[1].UnitCost, movements[1].AverageCostAfter, movements[1].CreatedAt));
    }

    [Fact]
    public async Task GetStockMovements_Returns404_ForAMissingProduct()
    {
        _readService.GetMovementsAsync(99, Arg.Any<CancellationToken>()).Returns((IReadOnlyList<StockMovement>?)null);

        await Assert.ThrowsAsync<NotFoundException>(
            () => new GetStockMovementsHandler(_readService).HandleAsync(new GetStockMovementsQuery(99), CancellationToken.None));
    }

    [Fact]
    public void ToDto_RejectsAMovementWithoutSource()
        => Assert.Throws<InvalidOperationException>(() => GetStockMovementsHandler.ToDto(new StockMovement { Id = 5 }));

    [Fact]
    public async Task DocumentLists_PassTheFiltersToTheReadServices()
    {
        var purchases = Substitute.For<IPurchaseReadService>();
        var sales = Substitute.For<ISaleReadService>();
        purchases.SearchAsync(1, DocumentStatus.Cancelled, Arg.Any<CancellationToken>()).Returns([]);
        sales.SearchAsync(2, DocumentStatus.Confirmed, Arg.Any<CancellationToken>()).Returns([]);

        Assert.Empty(await new GetPurchasesHandler(purchases).HandleAsync(new GetPurchasesQuery(1, DocumentStatus.Cancelled), CancellationToken.None));
        Assert.Empty(await new GetSalesHandler(sales).HandleAsync(new GetSalesQuery(2, DocumentStatus.Confirmed), CancellationToken.None));
        await purchases.Received(1).SearchAsync(1, DocumentStatus.Cancelled, Arg.Any<CancellationToken>());
        await sales.Received(1).SearchAsync(2, DocumentStatus.Confirmed, Arg.Any<CancellationToken>());
    }
}
