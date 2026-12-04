using FluentValidation;
using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Application.Common.Exceptions;
using Siesa.Business.Application.Modules.Inventory.Contracts;
using Siesa.Business.Domain.Catalog;

namespace Siesa.Business.Application.Modules.Catalog.Products;

// ---------- Create (HU-01) ----------

public sealed record CreateProductCommand(string Sku, string Name, decimal SalePrice, int MinStockThreshold) : ICommand<ProductDto>;

public sealed class CreateProductValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductValidator()
    {
        RuleFor(command => command.Sku).NotEmpty().WithMessage("SKU is required.")
            .Must(sku => sku is null || sku.Trim().Length > 0).WithMessage("SKU is required.")
            .MaximumLength(ProductRules.SkuMaxLength);
        RuleFor(command => command.Name).NotEmpty().WithMessage("Name is required.")
            .Must(name => name is null || name.Trim().Length > 0).WithMessage("Name is required.")
            .MaximumLength(ProductRules.NameMaxLength);
        RuleFor(command => command.SalePrice).GreaterThanOrEqualTo(0).WithMessage("Sale price must be greater than or equal to 0.");
        RuleFor(command => command.MinStockThreshold).GreaterThanOrEqualTo(0).WithMessage("Minimum stock threshold must be greater than or equal to 0.");
    }
}

/// <summary>
/// Creates a product with zero stock and zero average cost (RN-02). The SKU is normalized and must be unique (RN-01).
/// </summary>
public sealed class CreateProductHandler(
    IProductRepository products,
    IProductReadService readService,
    IInventoryService inventory,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : ICommandHandler<CreateProductCommand, ProductDto>
{
    public async Task<ProductDto> HandleAsync(CreateProductCommand request, CancellationToken cancellationToken)
    {
        var sku = ProductRules.NormalizeSku(request.Sku);
        if (await products.ExistsBySkuAsync(sku, cancellationToken))
        {
            throw new ConflictException("Duplicate SKU", $"A product with SKU '{sku}' already exists.");
        }

        var now = clock.GetUtcNow();
        var product = new Product
        {
            Sku = sku,
            Name = request.Name.Trim(),
            SalePrice = request.SalePrice,
            MinStockThreshold = request.MinStockThreshold,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now,
        };

        await products.AddAsync(product, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken); // flush inside the transaction to obtain the id
        await inventory.InitializeStockAsync(product.Id, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return (await readService.GetByIdAsync(product.Id, cancellationToken))!;
    }
}

// ---------- Update (HU-01) ----------

/// <summary>Updates the editable fields only. SKU, stock and average cost are never changed here (RN-02).</summary>
public sealed record UpdateProductCommand(long Id, string Name, decimal SalePrice, int MinStockThreshold) : ICommand<ProductDto>;

public sealed class UpdateProductValidator : AbstractValidator<UpdateProductCommand>
{
    public UpdateProductValidator()
    {
        RuleFor(command => command.Name).NotEmpty().WithMessage("Name is required.")
            .Must(name => name is null || name.Trim().Length > 0).WithMessage("Name is required.")
            .MaximumLength(ProductRules.NameMaxLength);
        RuleFor(command => command.SalePrice).GreaterThanOrEqualTo(0).WithMessage("Sale price must be greater than or equal to 0.");
        RuleFor(command => command.MinStockThreshold).GreaterThanOrEqualTo(0).WithMessage("Minimum stock threshold must be greater than or equal to 0.");
    }
}

public sealed class UpdateProductHandler(
    IProductRepository products,
    IProductReadService readService,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : ICommandHandler<UpdateProductCommand, ProductDto>
{
    public async Task<ProductDto> HandleAsync(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        var product = await products.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException("Product", request.Id);

        product.Name = request.Name.Trim();
        product.SalePrice = request.SalePrice;
        product.MinStockThreshold = request.MinStockThreshold;
        product.UpdatedAt = clock.GetUtcNow();
        products.Update(product);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return (await readService.GetByIdAsync(product.Id, cancellationToken))!;
    }
}

// ---------- Activate / deactivate (HU-01, RN-10) ----------

/// <summary>Soft activation/deactivation. Products are never deleted, so their history stays intact.</summary>
public sealed record SetProductStatusCommand(long Id, bool IsActive) : ICommand;

public sealed class SetProductStatusHandler(IProductRepository products, TimeProvider clock) : ICommandHandler<SetProductStatusCommand>
{
    public async Task<Unit> HandleAsync(SetProductStatusCommand request, CancellationToken cancellationToken)
    {
        var product = await products.GetByIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException("Product", request.Id);

        product.IsActive = request.IsActive;
        product.UpdatedAt = clock.GetUtcNow();
        products.Update(product);
        return Unit.Value;
    }
}
