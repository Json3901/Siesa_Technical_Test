namespace Siesa.Business.Domain.Common;

/// <summary>
/// Base type for every persisted entity. Identifiers are database-generated identities.
/// </summary>
public abstract class Entity
{
    public long Id { get; set; }
}
