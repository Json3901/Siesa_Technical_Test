using Siesa.Business.Application.Abstractions.Messaging;
using Siesa.Business.Application.Abstractions.Persistence;

namespace Siesa.Business.Application.Common.Behaviors;

/// <summary>
/// Single place where write transactions are opened and committed (RN-04).
/// Commands run inside one database transaction: any exception rolls back every change.
/// Queries pass through untouched. If a transaction is already active, the command joins it.
/// </summary>
public sealed class TransactionBehavior<TRequest, TResult>(IUnitOfWork unitOfWork)
    : IPipelineBehavior<TRequest, TResult>
    where TRequest : IRequest<TResult>
{
    public async Task<TResult> HandleAsync(TRequest request, RequestHandlerDelegate<TResult> next, CancellationToken cancellationToken)
    {
        if (request is not ICommandMarker || unitOfWork.HasActiveTransaction)
        {
            return await next();
        }

        await unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            var result = await next();
            await unitOfWork.SaveChangesAsync(cancellationToken);
            await unitOfWork.CommitAsync(cancellationToken);
            return result;
        }
        catch
        {
            await unitOfWork.RollbackAsync(CancellationToken.None);
            throw;
        }
    }
}
