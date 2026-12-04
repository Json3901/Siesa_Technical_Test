using Microsoft.EntityFrameworkCore;

namespace Siesa.Business.Infrastructure.Persistence;

/// <summary>
/// Single database context for every module. Each module maps its tables to its own PostgreSQL schema
/// (catalog, inventory, purchasing, sales) through the configurations in <c>Configurations/&lt;Module&gt;</c>,
/// so cross-module operations share one native transaction (RN-04).
/// </summary>
public sealed class BusinessDbContext(DbContextOptions<BusinessDbContext> options) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BusinessDbContext).Assembly);
    }
}
