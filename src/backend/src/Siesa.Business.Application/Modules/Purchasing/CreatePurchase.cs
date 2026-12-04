using FluentValidation;
using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Application.Common;
using Siesa.Business.Application.Modules.Catalog.Contracts;
using Siesa.Business.Application.Modules.Inventory.Contracts;
using Siesa.Business.Domain.Common;
using Siesa.Business.Domain.Inventory;
using Siesa.Business.Domain.Purchasing;

namespace Siesa.Business.Application.Modules.Purchasing;

public sealed record CreatePurchaseLine(long ProductId, int Quantity, decimal UnitCost);

/// <summary>HU-06: registers and confirms a purchase, adding its units to stock.</summary>
public sealed record CreatePurchaseCommand(long SupplierId, IReadOnlyList<CreatePurchaseLine> Lines) : ICommand<PurchaseDto>;

public sealed class CreatePurchaseValidator : AbstractValidator<CreatePurchaseCommand>
{
    public CreatePurchaseValidator()
    {
        RuleFor(command => command.SupplierId).GreaterThan(0).WithMessage("Supplier is required.");
        RuleFor(command => command.Lines).NotEmpty().WithMessage("The purchase must have at least one line.");
        RuleForEach(command => command.Lines).ChildRules(line =>
        {
            line.RuleFor(item => item.ProductId).GreaterThan(0).WithMessage("Product is required.");
            line.RuleFor(item => item.Quantity).GreaterThan(0).WithMessage("Quantity must be greater than 0.");
            line.RuleFor(item => item.UnitCost).GreaterThanOrEqualTo(0).WithMessage("Unit cost must be greater than or equal to 0.")
                .PrecisionScale(18, 2, ignoreTrailingZeros: true).WithMessage("Unit cost can have at most 2 decimals.");
        });
        RuleFor(command => command.Lines).Custom((lines, context) =>
        {
            // HU-06.3: lines are never merged, because merging different costs would silently change the average cost.
            foreach (var productId in (lines ?? []).GroupBy(line => line.ProductId).Where(group => group.Count() > 1).Select(group => group.Key))
            {
                context.AddFailure("Lines", $"Product '{productId}' appears more than once in the purchase.");
            }
        });
    }
}

public sealed class CreatePurchaseHandler(
    ICatalogLookup catalog,
    IInventoryService inventory,
    IRepository<Purchase> purchases,
    IPurchaseReadService readService,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : ICommandHandler<CreatePurchaseCommand, PurchaseDto>
{
    public async Task<PurchaseDto> HandleAsync(CreatePurchaseCommand request, CancellationToken cancellationToken)
    {
        // RN-10: supplier and products must exist (404) and be active (422).
        await catalog.EnsureActiveSupplierAsync(request.SupplierId, cancellationToken);
        await catalog.GetActiveProductsAsync(request.Lines.Select(line => line.ProductId).ToList(), cancellationToken);

        var lines = request.Lines
            .Select(line => new PurchaseLine
            {
                ProductId = line.ProductId,
                Quantity = line.Quantity,
                UnitCost = line.UnitCost,
                LineTotal = Money.RoundAmount(line.Quantity * line.UnitCost),
            })
            .ToList();
        var purchase = new Purchase
        {
            SupplierId = request.SupplierId,
            Status = DocumentStatus.Confirmed,
            TotalAmount = Money.RoundAmount(lines.Sum(line => line.LineTotal)),
            CreatedAt = clock.GetUtcNow(),
            Lines = lines,
        };

        await purchases.AddAsync(purchase, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken); // the ledger references the purchase id

        // RN-02 / RN-05: stock and average cost change only through the inventory module, in this same transaction.
        await inventory.ReceiveAsync(
            StockMovementType.PurchaseIn,
            StockSource.Purchase(purchase.Id),
            lines.Select(line => new StockReceipt(line.ProductId, line.Quantity, line.UnitCost)).ToList(),
            cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return (await readService.GetByIdAsync(purchase.Id, cancellationToken))!;
    }
}

public sealed record GetPurchaseByIdQuery(long Id) : IQuery<PurchaseDto>;

public sealed class GetPurchaseByIdHandler(IPurchaseReadService readService) : IQueryHandler<GetPurchaseByIdQuery, PurchaseDto>
{
    public async Task<PurchaseDto> HandleAsync(GetPurchaseByIdQuery request, CancellationToken cancellationToken)
        => await readService.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new Common.Exceptions.NotFoundException("Purchase", request.Id);
}
