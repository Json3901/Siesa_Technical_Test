using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Application.Modules.Catalog.Partners;
using Siesa.Business.Application.Modules.Catalog.Products;
using Siesa.Business.Application.Modules.Inventory.Queries;
using Siesa.Business.Application.Modules.Inventory.Services;
using Siesa.Business.Application.Modules.Purchasing;
using Siesa.Business.Application.Modules.Sales;
using Siesa.Business.Infrastructure.Persistence;
using Siesa.Business.Infrastructure.Persistence.ReadServices;
using Siesa.Business.Infrastructure.Persistence.Repositories;

namespace Siesa.Business.Infrastructure;

public static class DependencyInjection
{
    public const string ConnectionStringName = "BusinessDb";

    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString(ConnectionStringName)
            ?? throw new InvalidOperationException($"Connection string '{ConnectionStringName}' is not configured.");

        services.AddDbContext<BusinessDbContext>(options => options
            .UseNpgsql(connectionString)
            .UseSnakeCaseNamingConvention());

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

        // Catalog
        services.AddScoped<IProductRepository, ProductRepository>();
        services.AddScoped<IProductReadService, ProductReadService>();
        services.AddScoped(typeof(IPartnerReadService<>), typeof(PartnerReadService<>));

        // Inventory
        services.AddScoped<IProductStockRepository, ProductStockRepository>();
        services.AddScoped<IInventoryReadService, InventoryReadService>();

        // Purchasing
        services.AddScoped<IPurchaseRepository, PurchaseRepository>();
        services.AddScoped<IPurchaseReadService, PurchaseReadService>();

        // Sales
        services.AddScoped<ISaleRepository, SaleRepository>();
        services.AddScoped<ISaleReadService, SaleReadService>();

        services.AddHealthChecks().AddDbContextCheck<BusinessDbContext>("database");

        return services;
    }

    /// <summary>
    /// Applies pending EF Core migrations. Called at startup in Development to keep the README short.
    /// </summary>
    public static async Task MigrateDatabaseAsync(this IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<BusinessDbContext>();
        await context.Database.MigrateAsync(cancellationToken);
    }
}
