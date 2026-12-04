using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using Siesa.Business.Application.Abstractions.Messaging;

namespace Siesa.Business.Application.Common.Dispatching;

/// <summary>
/// Resolves the handler of a request from the DI container and runs it wrapped by every registered
/// <see cref="IPipelineBehavior{TRequest,TResult}"/>, in registration order (first registered = outermost).
/// </summary>
public sealed class Dispatcher(IServiceProvider serviceProvider) : IDispatcher
{
    private static readonly ConcurrentDictionary<(Type Request, Type Result), RequestExecutor> Executors = new();

    public Task<TResult> SendAsync<TResult>(ICommand<TResult> command, CancellationToken cancellationToken = default)
        => DispatchAsync(command, cancellationToken);

    public Task<TResult> QueryAsync<TResult>(IQuery<TResult> query, CancellationToken cancellationToken = default)
        => DispatchAsync(query, cancellationToken);

    private async Task<TResult> DispatchAsync<TResult>(IRequest<TResult> request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var executor = Executors.GetOrAdd(
            (request.GetType(), typeof(TResult)),
            static key => (RequestExecutor)Activator.CreateInstance(
                typeof(RequestExecutor<,>).MakeGenericType(key.Request, key.Result))!);

        var result = await executor.ExecuteAsync(request, serviceProvider, cancellationToken);
        return (TResult)result!;
    }

    private abstract class RequestExecutor
    {
        public abstract Task<object?> ExecuteAsync(object request, IServiceProvider services, CancellationToken cancellationToken);
    }

    private sealed class RequestExecutor<TRequest, TResult> : RequestExecutor
        where TRequest : IRequest<TResult>
    {
        public override async Task<object?> ExecuteAsync(object request, IServiceProvider services, CancellationToken cancellationToken)
        {
            var typedRequest = (TRequest)request;
            var handler = services.GetService<IRequestHandler<TRequest, TResult>>()
                ?? throw new InvalidOperationException($"No handler registered for '{typeof(TRequest).Name}'.");

            RequestHandlerDelegate<TResult> pipeline = () => handler.HandleAsync(typedRequest, cancellationToken);

            foreach (var behavior in services.GetServices<IPipelineBehavior<TRequest, TResult>>().Reverse())
            {
                var next = pipeline;
                pipeline = () => behavior.HandleAsync(typedRequest, next, cancellationToken);
            }

            return await pipeline();
        }
    }
}
