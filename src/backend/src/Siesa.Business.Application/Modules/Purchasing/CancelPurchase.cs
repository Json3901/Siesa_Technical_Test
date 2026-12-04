using FluentValidation;
using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Application.Common;
using Siesa.Business.Application.Common.Exceptions;
using Siesa.Business.Application.Modules.Catalog.Contracts;
using Siesa.Business.Application.Modules.Inventory.Contracts;
using Siesa.Business.Domain.Common;
using Siesa.Business.Domain.Inventory;
using Siesa.Business.Domain.Purchasing;

namespace Siesa.Business.Application.Modules.Purchasing;

public interface IPurchaseRepository : IRepository<Purchase>
{
    /// <summary>Loads the purchase with its lines and locks its row until the transaction ends (RN-08).</summary>
    Task<Purchase?> GetForUpdateAsync(long id, CancellationToken cancellationToken = default);
}

/// <summary>HU-07: cancels a confirmed purchase, taking its units back out of stock.</summary>
public sealed record CancelPurchaseCommand(long PurchaseId, string Reason) : ICommand<PurchaseDto>;

public sealed class CancelPurchaseValidator : AbstractValidator<CancelPurchaseCommand>
{
    public CancelPurchaseValidator() => RuleFor(command => command.Reason).ValidCancellationReason();
}

public sealed class CancelPurchaseHandler(
    IPurchaseRepository purchases,
    ICatalogLookup catalog,
    IInventoryService inventory,
    IPurchaseReadService readService,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : ICommandHandler<CancelPurchaseCommand, PurchaseDto>
{
    private const string InsufficientStockPrefix = "Insufficient stock for ";

    public async Task<PurchaseDto> HandleAsync(CancelPurchaseCommand request, CancellationToken cancellationToken)
    {
        // The document is locked first, then the balances: two cancellations of the same purchase are serialized.
        var purchase = await purchases.GetForUpdateAsync(request.PurchaseId, cancellationToken)
            ?? throw new NotFoundException("Purchase", request.PurchaseId);
        if (purchase.Status == DocumentStatus.Cancelled)
        {
            throw new ConflictException("Purchase already cancelled", $"Purchase '{PurchaseNumbers.Format(purchase.Id)}' is already cancelled.");
        }

        var skus = await catalog.GetSkusAsync(purchase.Lines.Select(line => line.ProductId).ToList(), cancellationToken);
        try
        {
            // RN-03: the units bought may have been sold already. RN-12: the exit keeps the average cost;
            // it is recorded at the cost of the original line.
            await inventory.IssueAsync(
                StockMovementType.PurchaseCancelOut,
                StockSource.Purchase(purchase.Id),
                purchase.Lines.Select(line => new StockIssue(line.ProductId, line.Quantity, line.UnitCost, skus.GetValueOrDefault(line.ProductId))).ToList(),
                cancellationToken);
        }
        catch (ConflictException error) when (error.Message.StartsWith(InsufficientStockPrefix, StringComparison.Ordinal))
        {
            throw new ConflictException(
                "Insufficient stock",
                $"Cannot cancel purchase: insufficient stock to reverse {error.Message[InsufficientStockPrefix.Length..]}");
        }

        purchase.Status = DocumentStatus.Cancelled;
        purchase.CancelledAt = clock.GetUtcNow();
        purchase.CancellationReason = request.Reason.Trim();
        purchases.Update(purchase);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return (await readService.GetByIdAsync(purchase.Id, cancellationToken))!;
    }
}
