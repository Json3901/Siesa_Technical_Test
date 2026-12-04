using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Siesa.Business.Infrastructure.Persistence;

/// <summary>
/// Used only by the <c>dotnet ef</c> tooling to generate migrations, which never connect to the database.
/// A real connection string can be supplied through <c>ConnectionStrings__BusinessDb</c>; none is stored in code.
/// </summary>
[ExcludeFromCodeCoverage]
internal sealed class BusinessDbContextFactory : IDesignTimeDbContextFactory<BusinessDbContext>
{
    public BusinessDbContext CreateDbContext(string[] args)
        => new(new DbContextOptionsBuilder<BusinessDbContext>()
            .UseNpgsql(Environment.GetEnvironmentVariable("ConnectionStrings__BusinessDb") ?? "Host=localhost;Database=siesa_business")
            .UseSnakeCaseNamingConvention()
            .Options);
}
