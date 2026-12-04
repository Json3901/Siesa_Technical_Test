using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Siesa.Business.Application.Common.Exceptions;

namespace Siesa.Business.Api.ErrorHandling;

/// <summary>
/// Maps application exceptions to RFC 9457 ProblemDetails responses (design.md §3.3).
/// Unexpected exceptions are left to the default handler (HTTP 500).
/// </summary>
public sealed class AppExceptionHandler(IProblemDetailsService problemDetailsService) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        if (exception is not AppException appException)
        {
            return false;
        }

        var status = appException switch
        {
            ValidationException => StatusCodes.Status400BadRequest,
            NotFoundException => StatusCodes.Status404NotFound,
            ConflictException => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status422UnprocessableEntity,
        };

        ProblemDetails problem = appException is ValidationException validation
            ? new ValidationProblemDetails(validation.Errors.ToDictionary(pair => pair.Key, pair => pair.Value))
            : new ProblemDetails();

        problem.Status = status;
        problem.Title = appException.Title;
        problem.Detail = appException.Message;

        httpContext.Response.StatusCode = status;
        return await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = problem,
            Exception = exception,
        });
    }
}
