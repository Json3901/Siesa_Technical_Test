using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Application.Modules.Catalog.Partners;
using Siesa.Business.Application.Modules.Catalog.Products;
using Siesa.Business.Application.Modules.Purchasing;

namespace Siesa.Business.Api.Seeding;

/// <summary>
/// Loads demo data on the first start in Development. Everything goes through the dispatcher, so the seed
/// follows the same rules as the UI: the initial stock enters through a real purchase that leaves
/// <c>PurchaseIn</c> movements in the Stock Ledger (RN-02, RN-05).
/// </summary>
public static class DemoDataSeeder
{
    private static readonly (string Sku, string Name, decimal Price, int MinStock, int Quantity, decimal Cost)[] Products =
    [
        ("LAP-001", "Laptop 14\" Core i5 16GB", 3_200_000m, 3, 10, 2_450_000m),
        ("MON-024", "Monitor 24\" Full HD", 780_000m, 5, 15, 520_000m),
        ("KEY-101", "Mechanical keyboard", 210_000m, 10, 25, 128_500m),
        ("MOU-201", "Wireless mouse", 85_000m, 10, 40, 41_200m),
        ("HDP-301", "Noise cancelling headphones", 450_000m, 4, 4, 300_000m),
        ("CAB-401", "USB-C cable 2m", 35_000m, 20, 0, 0m),
    ];

    public static async Task SeedAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<IDispatcher>();

        if ((await dispatcher.QueryAsync(new GetProductsQuery(null, null), cancellationToken)).Count > 0)
        {
            return; // already seeded (or the user created data)
        }

        var products = new List<(ProductDto Product, int Quantity, decimal Cost)>();
        foreach (var item in Products)
        {
            var product = await dispatcher.SendAsync(new CreateProductCommand(item.Sku, item.Name, item.Price, item.MinStock), cancellationToken);
            products.Add((product, item.Quantity, item.Cost));
        }

        var supplier = await dispatcher.SendAsync(
            new CreateSupplierCommand("Tech Distribuciones SAS", "900123456-7", "ventas@techdistribuciones.test", "+57 601 555 0101"), cancellationToken);
        await dispatcher.SendAsync(
            new CreateSupplierCommand("Global Accesorios Ltda", "800987654-3", "pedidos@globalaccesorios.test", null), cancellationToken);
        await dispatcher.SendAsync(
            new CreateCustomerCommand("Comercializadora Andina SAS", "901222333-1", "compras@andina.test", "+57 604 555 0202"), cancellationToken);
        await dispatcher.SendAsync(
            new CreateCustomerCommand("Laura Gómez", null, "laura.gomez@example.test", "+57 300 555 0303"), cancellationToken);

        var lines = products
            .Where(item => item.Quantity > 0)
            .Select(item => new CreatePurchaseLine(item.Product.Id, item.Quantity, item.Cost))
            .ToList();
        await dispatcher.SendAsync(new CreatePurchaseCommand(supplier.Id, lines), cancellationToken);
    }
}
