namespace Siesa.Business.Application.Common.Exceptions;

/// <summary>
/// Base type for expected business and validation failures. The presentation layer maps each subtype to an HTTP status.
/// </summary>
public abstract class AppException(string title, string message) : Exception(message)
{
    public string Title { get; } = title;
}

/// <summary>
/// Invalid input (HTTP 400). <see cref="Errors"/> holds the messages per field, e.g. <c>lines[1].quantity</c>.
/// </summary>
public sealed class ValidationException(IReadOnlyDictionary<string, string[]> errors)
    : AppException("Validation failed", "One or more validation errors occurred.")
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}

/// <summary>
/// The requested resource does not exist (HTTP 404).
/// </summary>
public sealed class NotFoundException(string resource, object key)
    : AppException("Resource not found", $"{resource} '{key}' was not found.");

/// <summary>
/// The operation conflicts with the current state: duplicate SKU, insufficient stock, already cancelled (HTTP 409).
/// </summary>
public sealed class ConflictException(string title, string message) : AppException(title, message);

/// <summary>
/// The request is well formed but breaks a business rule, e.g. an inactive product (HTTP 422).
/// </summary>
public sealed class BusinessRuleException(string title, string message) : AppException(title, message);
