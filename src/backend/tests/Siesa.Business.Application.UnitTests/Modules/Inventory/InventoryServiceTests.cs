using NSubstitute;
using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Application.Modules.Inventory.Services;
using Siesa.Business.Domain.Inventory;

namespace Siesa.Business.Application.UnitTests.Modules.Inventory;

public sealed class InventoryServiceTests
{
    [Fact]
    public async Task InitializeStock_AddsAZeroBalanceForTheProduct()
    {
        var stocks = Substitute.For<IRepository<ProductStock>>();
        var service = new InventoryService(stocks, new FixedClock());

        await service.InitializeStockAsync(5);

        await stocks.Received(1).AddAsync(
            Arg.Is<ProductStock>(stock => stock.Id == 5 && stock.CurrentStock == 0 && stock.AverageCost == 0m && stock.UpdatedAt == FixedClock.Now),
            Arg.Any<CancellationToken>());
    }
}
