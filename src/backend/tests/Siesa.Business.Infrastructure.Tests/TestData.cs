using Siesa.Business.Domain.Catalog;
using Siesa.Business.Domain.Inventory;
using Siesa.Business.Infrastructure.Persistence;

namespace Siesa.Business.Infrastructure.Tests;

/// <summary>Inserts catalog rows straight through EF for persistence tests (no business rules involved).</summary>
public static class TestData
{
    public static readonly DateTimeOffset Now = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);

    public static string NewSku() => $"T-{Guid.NewGuid():N}"[..20].ToUpperInvariant();

    public static async Task<Product> ProductAsync(PostgresFixture fixture, int stock = 0, decimal averageCost = 0m, string? name = null)
    {
        await using var context = fixture.CreateContext();
        var product = new Product { Sku = NewSku(), Name = name ?? "Test product", SalePrice = 10m, IsActive = true, CreatedAt = Now, UpdatedAt = Now };
        context.Add(product);
        await context.SaveChangesAsync();
        context.Add(new ProductStock { Id = product.Id, CurrentStock = stock, AverageCost = averageCost, UpdatedAt = Now });
        await context.SaveChangesAsync();
        return product;
    }

    public static async Task<TPartner> PartnerAsync<TPartner>(PostgresFixture fixture, string name = "Partner") where TPartner : BusinessPartner, new()
    {
        await using var context = fixture.CreateContext();
        var partner = new TPartner { Name = name, IsActive = true, CreatedAt = Now, UpdatedAt = Now };
        context.Add(partner);
        await context.SaveChangesAsync();
        return partner;
    }

    public static Task<Supplier> SupplierAsync(PostgresFixture fixture, string name = "Supplier") => PartnerAsync<Supplier>(fixture, name);

    public static Task<Customer> CustomerAsync(PostgresFixture fixture, string name = "Customer") => PartnerAsync<Customer>(fixture, name);
}
