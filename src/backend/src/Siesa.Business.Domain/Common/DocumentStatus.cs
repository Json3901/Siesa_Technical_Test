namespace Siesa.Business.Domain.Common;

/// <summary>
/// Lifecycle of a purchase or sale document. A document is created confirmed and can only be cancelled (RN-07).
/// </summary>
public enum DocumentStatus
{
    Confirmed,
    Cancelled,
}
