using Siesa.Business.Domain.Common;

namespace Siesa.Business.Domain.Catalog;

/// <summary>Common shape of suppliers and customers (HU-02). Each one is stored in its own table.</summary>
public abstract class BusinessPartner : Entity
{
    public string Name { get; set; } = string.Empty;

    public string? TaxId { get; set; }

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}

/// <summary>Party that sells products to the company (purchases).</summary>
public sealed class Supplier : BusinessPartner;

/// <summary>Party that buys products from the company (sales).</summary>
public sealed class Customer : BusinessPartner;
