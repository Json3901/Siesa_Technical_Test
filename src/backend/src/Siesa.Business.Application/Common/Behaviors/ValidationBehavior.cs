using FluentValidation;
using Siesa.Business.Application.Abstractions.Messaging;
using ValidationException = Siesa.Business.Application.Common.Exceptions.ValidationException;

namespace Siesa.Business.Application.Common.Behaviors;

/// <summary>
/// Runs every FluentValidation validator registered for the request and stops the pipeline with a
/// <see cref="ValidationException"/> (HTTP 400) when any rule fails.
/// </summary>
public sealed class ValidationBehavior<TRequest, TResult>(IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResult>
    where TRequest : IRequest<TResult>
{
    public async Task<TResult> HandleAsync(TRequest request, RequestHandlerDelegate<TResult> next, CancellationToken cancellationToken)
    {
        var context = new ValidationContext<TRequest>(request);
        var failures = new List<FluentValidation.Results.ValidationFailure>();

        foreach (var validator in validators)
        {
            var result = await validator.ValidateAsync(context, cancellationToken);
            failures.AddRange(result.Errors);
        }

        if (failures.Count > 0)
        {
            var errors = failures
                .GroupBy(failure => failure.PropertyName, StringComparer.Ordinal)
                .ToDictionary(group => group.Key, group => group.Select(failure => failure.ErrorMessage).ToArray(), StringComparer.Ordinal);

            throw new ValidationException(errors);
        }

        return await next();
    }
}
