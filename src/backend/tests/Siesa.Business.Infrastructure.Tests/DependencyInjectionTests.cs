using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Infrastructure.Persistence;

namespace Siesa.Business.Infrastructure.Tests;

[Collection(PostgresCollection.Name)]
public sealed class DependencyInjectionTests(PostgresFixture fixture)
{
    [Fact]
    public void AddInfrastructure_Throws_WhenTheConnectionStringIsMissing()
    {
        var configuration = new ConfigurationBuilder().Build();

        var exception = Assert.Throws<InvalidOperationException>(() => new ServiceCollection().AddInfrastructure(configuration));

        Assert.Contains(DependencyInjection.ConnectionStringName, exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task AddInfrastructure_RegistersPersistenceServices_AndMigratesTheDatabase()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                [$"ConnectionStrings:{DependencyInjection.ConnectionStringName}"] = fixture.ConnectionString,
            })
            .Build();
        var services = new ServiceCollection().AddLogging().AddInfrastructure(configuration);
        await using var provider = services.BuildServiceProvider();

        await provider.MigrateDatabaseAsync();

        await using var scope = provider.CreateAsyncScope();
        Assert.IsType<UnitOfWork>(scope.ServiceProvider.GetRequiredService<IUnitOfWork>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<BusinessDbContext>());
    }
}
