using FluentValidation;
using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Application.Common;
using Siesa.Business.Application.Modules.Catalog.Contracts;
using Siesa.Business.Application.Modules.Inventory.Contracts;
using Siesa.Business.Domain.Inventory;

namespace Siesa.Business.Application.Modules.Inventory.Adjustments;

/// <summary>Recorded adjustment with the resulting balance (HU-05).</summary>
public sealed record InventoryAdjustmentDto(
    long Id,
    string Number,
    long ProductId,
    string Sku,
    AdjustmentType Type,
    int Quantity,
    decimal UnitCost,
    string Reason,
    int BalanceAfter,
    decimal AverageCostAfter,
    DateTimeOffset CreatedAt);

/// <summary>HU-05: manual entry (initial load, found units) or exit (damage, loss) of stock.</summary>
public sealed record CreateInventoryAdjustmentCommand(long ProductId, AdjustmentType Type, int Quantity, decimal? UnitCost, string Reason)
    : ICommand<InventoryAdjustmentDto>;

public sealed class CreateInventoryAdjustmentValidator : AbstractValidator<CreateInventoryAdjustmentCommand>
{
    public CreateInventoryAdjustmentValidator()
    {
        RuleFor(command => command.ProductId).GreaterThan(0).WithMessage("Product is required.");
        RuleFor(command => command.Type).IsInEnum().WithMessage("Type must be 'In' or 'Out'.");
        RuleFor(command => command.Quantity).GreaterThan(0).WithMessage("Quantity must be greater than 0.");
        RuleFor(command => command.Reason).ValidReason();

        // RN-11: only entries carry a cost; exits leave at the current average cost (RN-12).
        When(command => command.Type == AdjustmentType.In, () =>
            RuleFor(command => command.UnitCost)
                .Cascade(CascadeMode.Stop)
                .NotNull().WithMessage("Unit cost is required for an entry adjustment.")
                .GreaterThanOrEqualTo(0).WithMessage("Unit cost must be greater than or equal to 0.")
                .PrecisionScale(18, 2, ignoreTrailingZeros: true).WithMessage("Unit cost can have at most 2 decimals."));
        When(command => command.Type == AdjustmentType.Out, () =>
            RuleFor(command => command.UnitCost).Null().WithMessage("Unit cost is not accepted for an exit adjustment: it uses the average cost."));
    }
}

public sealed class CreateInventoryAdjustmentHandler(
    ICatalogLookup catalog,
    IInventoryService inventory,
    IRepository<InventoryAdjustment> adjustments,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : ICommandHandler<CreateInventoryAdjustmentCommand, InventoryAdjustmentDto>
{
    public async Task<InventoryAdjustmentDto> HandleAsync(CreateInventoryAdjustmentCommand request, CancellationToken cancellationToken)
    {
        // RN-10: the product must exist (404) and be active (422).
        var product = (await catalog.GetActiveProductsAsync([request.ProductId], cancellationToken))[request.ProductId];

        var adjustment = new InventoryAdjustment
        {
            ProductId = request.ProductId,
            Type = request.Type,
            Quantity = request.Quantity,
            UnitCost = request.UnitCost ?? 0m,
            Reason = request.Reason.Trim(),
            CreatedAt = clock.GetUtcNow(),
        };
        await adjustments.AddAsync(adjustment, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken); // the ledger references the adjustment id

        var source = StockSource.Adjustment(adjustment.Id);
        var movement = request.Type == AdjustmentType.In
            ? (await inventory.ReceiveAsync(
                StockMovementType.AdjustmentIn, source, [new StockReceipt(request.ProductId, request.Quantity, adjustment.UnitCost)], cancellationToken))[0]
            : (await inventory.IssueAsync(
                StockMovementType.AdjustmentOut, source, [new StockIssue(request.ProductId, request.Quantity, Label: product.Sku)], cancellationToken))[0];

        adjustment.UnitCost = movement.UnitCost;
        adjustments.Update(adjustment);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new InventoryAdjustmentDto(
            adjustment.Id, DocumentNumbers.Adjustment(adjustment.Id), product.Id, product.Sku, adjustment.Type, adjustment.Quantity,
            adjustment.UnitCost, adjustment.Reason, movement.BalanceAfter, movement.AverageCostAfter, adjustment.CreatedAt);
    }
}
