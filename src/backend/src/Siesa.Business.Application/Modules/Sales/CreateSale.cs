using FluentValidation;
using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Application.Common;
using Siesa.Business.Application.Common.Exceptions;
using Siesa.Business.Application.Modules.Catalog.Contracts;
using Siesa.Business.Application.Modules.Inventory.Contracts;
using Siesa.Business.Domain.Common;
using Siesa.Business.Domain.Inventory;
using Siesa.Business.Domain.Sales;

namespace Siesa.Business.Application.Modules.Sales;

/// <summary>The client never sends prices: they are taken from the catalog and frozen (RN-06).</summary>
public sealed record CreateSaleLine(long ProductId, int Quantity);

/// <summary>HU-08: registers and confirms a sale, taking its units out of stock.</summary>
public sealed record CreateSaleCommand(long CustomerId, IReadOnlyList<CreateSaleLine> Lines) : ICommand<SaleDto>;

public sealed class CreateSaleValidator : AbstractValidator<CreateSaleCommand>
{
    public CreateSaleValidator()
    {
        RuleFor(command => command.CustomerId).GreaterThan(0).WithMessage("Customer is required.");
        RuleFor(command => command.Lines).NotEmpty().WithMessage("The sale must have at least one line.");
        RuleForEach(command => command.Lines).ChildRules(line =>
        {
            line.RuleFor(item => item.ProductId).GreaterThan(0).WithMessage("Product is required.");
            line.RuleFor(item => item.Quantity).GreaterThan(0).WithMessage("Quantity must be greater than 0.");
        });
        RuleFor(command => command.Lines).Custom((lines, context) =>
        {
            foreach (var productId in (lines ?? []).GroupBy(line => line.ProductId).Where(group => group.Count() > 1).Select(group => group.Key))
            {
                context.AddFailure("Lines", $"Product '{productId}' appears more than once in the sale.");
            }
        });
    }
}

public sealed class CreateSaleHandler(
    ICatalogLookup catalog,
    IInventoryService inventory,
    IRepository<Sale> sales,
    ISaleReadService readService,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : ICommandHandler<CreateSaleCommand, SaleDto>
{
    public async Task<SaleDto> HandleAsync(CreateSaleCommand request, CancellationToken cancellationToken)
    {
        // RN-10: customer and products must exist (404) and be active (422).
        await catalog.EnsureActiveCustomerAsync(request.CustomerId, cancellationToken);
        var products = await catalog.GetActiveProductsAsync(request.Lines.Select(line => line.ProductId).ToList(), cancellationToken);

        // RN-06: the current sale price is frozen in the line.
        var lines = request.Lines
            .Select(line => new SaleLine
            {
                ProductId = line.ProductId,
                Quantity = line.Quantity,
                UnitPrice = products[line.ProductId].SalePrice,
                LineTotal = Money.RoundAmount(line.Quantity * products[line.ProductId].SalePrice),
            })
            .ToList();
        var sale = new Sale
        {
            CustomerId = request.CustomerId,
            Status = DocumentStatus.Confirmed,
            TotalAmount = Money.RoundAmount(lines.Sum(line => line.LineTotal)),
            CreatedAt = clock.GetUtcNow(),
            Lines = lines,
        };

        await sales.AddAsync(sale, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken); // the ledger references the sale id

        // RN-03 / RN-08: the inventory locks the balances and rejects the whole sale (409) if any line lacks stock.
        var movements = await inventory.IssueAsync(
            StockMovementType.SaleOut,
            StockSource.Sale(sale.Id),
            lines.Select(line => new StockIssue(line.ProductId, line.Quantity, Label: products[line.ProductId].Sku)).ToList(),
            cancellationToken);

        // RN-06: the average cost read under the lock is frozen as the cost of the sale.
        foreach (var line in lines)
        {
            line.UnitCostSnapshot = movements.Single(movement => movement.ProductId == line.ProductId).UnitCost;
        }

        sales.Update(sale);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return (await readService.GetByIdAsync(sale.Id, cancellationToken))!;
    }
}

public sealed record GetSaleByIdQuery(long Id) : IQuery<SaleDto>;

public sealed class GetSaleByIdHandler(ISaleReadService readService) : IQueryHandler<GetSaleByIdQuery, SaleDto>
{
    public async Task<SaleDto> HandleAsync(GetSaleByIdQuery request, CancellationToken cancellationToken)
        => await readService.GetByIdAsync(request.Id, cancellationToken) ?? throw new NotFoundException("Sale", request.Id);
}
