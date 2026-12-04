using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Siesa.Business.Api.Seeding;
using Siesa.Business.Application;
using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Application.Modules.Catalog.Partners;
using Siesa.Business.Application.Modules.Catalog.Products;
using Siesa.Business.Application.Modules.Purchasing;
using Siesa.Business.Infrastructure;

namespace Siesa.Business.Api.IntegrationTests;

/// <summary>Runs the demo seed on its own empty database (same container), so other tests do not interfere.</summary>
[Collection(ApiCollection.Name)]
public sealed class DemoDataSeederTests(ApiFactory factory)
{
    [Fact]
    public async Task Seed_LoadsCatalogAndStockThroughAPurchase_OnlyOnce()
    {
        var database = $"seed_{Guid.NewGuid():N}";
        await using (var connection = new NpgsqlConnection(factory.ConnectionString))
        {
            await connection.OpenAsync();
            await using var create = new NpgsqlCommand($"CREATE DATABASE {database}", connection);
            await create.ExecuteNonQueryAsync();
        }

        var connectionString = new NpgsqlConnectionStringBuilder(factory.ConnectionString) { Database = database }.ConnectionString;
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { [$"ConnectionStrings:{Infrastructure.DependencyInjection.ConnectionStringName}"] = connectionString })
            .Build();
        await using var services = new ServiceCollection().AddLogging().AddApplication().AddInfrastructure(configuration).BuildServiceProvider();
        await services.MigrateDatabaseAsync();

        await DemoDataSeeder.SeedAsync(services);
        await DemoDataSeeder.SeedAsync(services); // second start: nothing new

        await using var scope = services.CreateAsyncScope();
        var dispatcher = scope.ServiceProvider.GetRequiredService<IDispatcher>();
        var products = await dispatcher.QueryAsync(new GetProductsQuery(null, null));
        var suppliers = await dispatcher.QueryAsync(new GetSuppliersQuery(null, null));
        var customers = await dispatcher.QueryAsync(new GetCustomersQuery(null, null));
        var purchase = await dispatcher.QueryAsync(new GetPurchaseByIdQuery(1));

        Assert.Equal(6, products.Count);
        Assert.Equal(2, suppliers.Count);
        Assert.Equal(2, customers.Count);
        Assert.Equal(5, purchase.Lines.Count);
        var laptop = products.Single(product => product.Sku == "LAP-001");
        Assert.Equal(10, laptop.CurrentStock);
        Assert.Equal(2_450_000m, laptop.AverageCost);
        Assert.Equal(0, products.Single(product => product.Sku == "CAB-401").CurrentStock);
    }
}
