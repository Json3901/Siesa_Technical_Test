namespace Siesa.Business.Application.Abstractions.Messaging;

/// <summary>
/// Marker for any message dispatched through <see cref="IDispatcher"/>.
/// </summary>
/// <typeparam name="TResult">Type produced by the handler.</typeparam>
public interface IRequest<out TResult>;

/// <summary>
/// Marker for write operations. Commands run inside a database transaction (RN-04).
/// </summary>
public interface ICommandMarker;

/// <summary>
/// A state-changing operation that returns <typeparamref name="TResult"/>.
/// </summary>
public interface ICommand<out TResult> : IRequest<TResult>, ICommandMarker;

/// <summary>
/// A state-changing operation with no meaningful result.
/// </summary>
public interface ICommand : ICommand<Unit>;

/// <summary>
/// A read-only operation that returns <typeparamref name="TResult"/>.
/// </summary>
public interface IQuery<out TResult> : IRequest<TResult>;

/// <summary>
/// Represents the absence of a result.
/// </summary>
public readonly record struct Unit
{
    public static readonly Unit Value;
}
