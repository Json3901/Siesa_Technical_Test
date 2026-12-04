using Microsoft.EntityFrameworkCore;
using Siesa.Business.Infrastructure.Persistence;
using Testcontainers.PostgreSql;

namespace Siesa.Business.Infrastructure.Tests;

/// <summary>
/// Starts one real PostgreSQL container for the whole test collection and applies the migrations.
/// InMemory/SQLite are not used on purpose: they do not support FOR UPDATE, transactions or the same constraints.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17").Build();

    public string ConnectionString => _container.GetConnectionString();

    public BusinessDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<BusinessDbContext>()
            .UseNpgsql(ConnectionString)
            .UseSnakeCaseNamingConvention()
            .Options;
        return new BusinessDbContext(options);
    }

    public async Task InitializeAsync()
    {
        await _container.StartAsync();
        await using var context = CreateContext();
        await context.Database.MigrateAsync();
    }

    public Task DisposeAsync() => _container.DisposeAsync().AsTask();
}

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "postgres";
}
