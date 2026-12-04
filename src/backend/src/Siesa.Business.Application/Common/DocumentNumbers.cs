namespace Siesa.Business.Application.Common;

/// <summary>
/// Human-readable document numbers shown in the UI and in the Stock Ledger (e.g. PUR-000004).
/// Shared so that the Inventory module can label ledger references without depending on other modules.
/// </summary>
public static class DocumentNumbers
{
    public static string Purchase(long id) => $"PUR-{id:D6}";

    public static string Sale(long id) => $"SAL-{id:D6}";

    public static string Adjustment(long id) => $"ADJ-{id:D6}";
}
