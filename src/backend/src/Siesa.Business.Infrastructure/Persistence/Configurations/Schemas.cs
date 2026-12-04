namespace Siesa.Business.Infrastructure.Persistence.Configurations;

/// <summary>One PostgreSQL schema per module.</summary>
internal static class Schemas
{
    public const string Catalog = "catalog";
    public const string Inventory = "inventory";
    public const string Purchasing = "purchasing";
    public const string Sales = "sales";
}
