using Microsoft.EntityFrameworkCore;
using Siesa.Business.Application.Abstractions.Persistence;
using Siesa.Business.Domain.Common;

namespace Siesa.Business.Infrastructure.Persistence;

/// <summary>
/// EF Core implementation of the generic repository. Specific repositories inherit from it.
/// </summary>
public class Repository<TEntity>(BusinessDbContext context) : IRepository<TEntity>
    where TEntity : Entity
{
    protected BusinessDbContext Context { get; } = context;

    protected DbSet<TEntity> Set => Context.Set<TEntity>();

    public Task<TEntity?> GetByIdAsync(long id, CancellationToken cancellationToken = default)
        => Set.FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken);

    public Task<bool> ExistsAsync(long id, CancellationToken cancellationToken = default)
        => Set.AnyAsync(entity => entity.Id == id, cancellationToken);

    public async Task AddAsync(TEntity entity, CancellationToken cancellationToken = default)
        => await Set.AddAsync(entity, cancellationToken);

    public void Update(TEntity entity) => Set.Update(entity);
}
