using Siesa.Business.Domain.Common;

namespace Siesa.Business.Application.Abstractions.Persistence;

/// <summary>
/// Generic write-side repository. It does not expose <c>IQueryable</c>: specific needs go in repositories
/// that extend this contract, and reads go through read services (CQRS).
/// There is intentionally no delete operation: documents and ledger entries are immutable (RN-07).
/// </summary>
public interface IRepository<TEntity>
    where TEntity : Entity
{
    Task<TEntity?> GetByIdAsync(long id, CancellationToken cancellationToken = default);

    Task<bool> ExistsAsync(long id, CancellationToken cancellationToken = default);

    Task AddAsync(TEntity entity, CancellationToken cancellationToken = default);

    void Update(TEntity entity);
}

/// <summary>
/// Unit of Work over the single database context. Only the transaction pipeline behavior should use it.
/// </summary>
public interface IUnitOfWork
{
    bool HasActiveTransaction { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    Task BeginTransactionAsync(CancellationToken cancellationToken = default);

    Task CommitAsync(CancellationToken cancellationToken = default);

    Task RollbackAsync(CancellationToken cancellationToken = default);
}
