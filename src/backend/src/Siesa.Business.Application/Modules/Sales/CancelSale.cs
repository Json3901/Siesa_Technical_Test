using FluentValidation;
using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Application.Common;
using Siesa.Business.Application.Common.Exceptions;
using Siesa.Business.Application.Modules.Inventory.Contracts;
using Siesa.Business.Domain.Common;
using Siesa.Business.Domain.Inventory;
using Siesa.Business.Domain.Sales;

namespace Siesa.Business.Application.Modules.Sales;

public interface ISaleRepository : IRepository<Sale>
{
    /// <summary>Loads the sale with its lines and locks its row until the transaction ends (RN-08).</summary>
    Task<Sale?> GetForUpdateAsync(long id, CancellationToken cancellationToken = default);
}

/// <summary>HU-09: cancels a confirmed sale, returning its units to stock.</summary>
public sealed record CancelSaleCommand(long SaleId, string Reason) : ICommand<SaleDto>;

public sealed class CancelSaleValidator : AbstractValidator<CancelSaleCommand>
{
    public CancelSaleValidator() => RuleFor(command => command.Reason).ValidCancellationReason();
}

public sealed class CancelSaleHandler(
    ISaleRepository sales,
    IInventoryService inventory,
    ISaleReadService readService,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : ICommandHandler<CancelSaleCommand, SaleDto>
{
    public async Task<SaleDto> HandleAsync(CancelSaleCommand request, CancellationToken cancellationToken)
    {
        var sale = await sales.GetForUpdateAsync(request.SaleId, cancellationToken)
            ?? throw new NotFoundException("Sale", request.SaleId);
        if (sale.Status == DocumentStatus.Cancelled)
        {
            throw new ConflictException("Sale already cancelled", $"Sale '{SaleNumbers.Format(sale.Id)}' is already cancelled.");
        }

        // RN-05: the returned units enter at the cost frozen in the sale and are averaged like any entry.
        await inventory.ReceiveAsync(
            StockMovementType.SaleCancelIn,
            StockSource.Sale(sale.Id),
            sale.Lines.Select(line => new StockReceipt(line.ProductId, line.Quantity, line.UnitCostSnapshot)).ToList(),
            cancellationToken);

        sale.Status = DocumentStatus.Cancelled;
        sale.CancelledAt = clock.GetUtcNow();
        sale.CancellationReason = request.Reason.Trim();
        sales.Update(sale);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return (await readService.GetByIdAsync(sale.Id, cancellationToken))!;
    }
}
