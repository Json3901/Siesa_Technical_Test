using System.Diagnostics.CodeAnalysis;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Siesa.Business.Infrastructure.Persistence;

/// <summary>Used only by the <c>dotnet ef</c> tooling to generate migrations.</summary>
[ExcludeFromCodeCoverage]
internal sealed class BusinessDbContextFactory : IDesignTimeDbContextFactory<BusinessDbContext>
{
    public BusinessDbContext CreateDbContext(string[] args)
        => new(new DbContextOptionsBuilder<BusinessDbContext>()
            .UseNpgsql("Host=localhost;Database=siesa_business;Username=siesa;Password=siesa_dev")
            .UseSnakeCaseNamingConvention()
            .Options);
}
