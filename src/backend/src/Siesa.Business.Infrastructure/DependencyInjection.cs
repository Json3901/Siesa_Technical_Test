using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Infrastructure.Persistence;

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
