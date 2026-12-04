using Siesa.Business.Application.Modules.Catalog.Products;

namespace Siesa.Business.Application.UnitTests.Modules.Catalog;

public sealed class ProductValidatorTests
{
    [Fact]
    public void Create_AcceptsAValidCommand()
        => Assert.True(new CreateProductValidator().Validate(new CreateProductCommand("A-1", "Laptop", 0m, 0)).IsValid);

    [Theory]
    [InlineData("", "Laptop", 1, 0, "Sku")]
    [InlineData("   ", "Laptop", 1, 0, "Sku")]
    [InlineData("A-1", "", 1, 0, "Name")]
    [InlineData("A-1", "   ", 1, 0, "Name")]
    [InlineData("A-1", "Laptop", -1, 0, "SalePrice")]
    [InlineData("A-1", "Laptop", 1, -1, "MinStockThreshold")]
    public void Create_RejectsInvalidFields(string sku, string name, decimal price, int threshold, string property)
    {
        var result = new CreateProductValidator().Validate(new CreateProductCommand(sku, name, price, threshold));

        Assert.Contains(result.Errors, error => error.PropertyName == property);
    }

    [Fact]
    public void Create_RejectsTooLongValues()
    {
        var result = new CreateProductValidator().Validate(
            new CreateProductCommand(new string('S', ProductRules.SkuMaxLength + 1), new string('N', ProductRules.NameMaxLength + 1), 1m, 0));

        Assert.Contains(result.Errors, error => error.PropertyName == "Sku");
        Assert.Contains(result.Errors, error => error.PropertyName == "Name");
    }

    [Fact]
    public void Create_ReportsNullsAsRequired()
    {
        var result = new CreateProductValidator().Validate(new CreateProductCommand(null!, null!, 1m, 0));

        Assert.Contains(result.Errors, error => error.PropertyName == "Sku");
        Assert.Contains(result.Errors, error => error.PropertyName == "Name");
    }

    [Fact]
    public void Create_ReportsBlankFieldsOnce()
    {
        var result = new CreateProductValidator().Validate(new CreateProductCommand("  ", "  ", 1m, 0));

        Assert.Equal(["Name is required.", "SKU is required."], result.Errors.Select(error => error.ErrorMessage).Order());
    }

    [Fact]
    public void Update_AcceptsAValidCommand()
        => Assert.True(new UpdateProductValidator().Validate(new UpdateProductCommand(1, "Laptop", 1m, 1)).IsValid);

    [Theory]
    [InlineData(null, 1, 0, "Name")]
    [InlineData("  ", 1, 0, "Name")]
    [InlineData("Laptop", -0.01, 0, "SalePrice")]
    [InlineData("Laptop", 1, -5, "MinStockThreshold")]
    public void Update_RejectsInvalidFields(string? name, decimal price, int threshold, string property)
    {
        var result = new UpdateProductValidator().Validate(new UpdateProductCommand(1, name!, price, threshold));

        Assert.Contains(result.Errors, error => error.PropertyName == property);
    }

    [Fact]
    public void Update_RejectsTooLongName()
        => Assert.False(new UpdateProductValidator().Validate(
            new UpdateProductCommand(1, new string('N', ProductRules.NameMaxLength + 1), 1m, 0)).IsValid);
}
