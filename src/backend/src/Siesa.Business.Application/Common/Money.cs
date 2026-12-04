namespace Siesa.Business.Application.Common;

/// <summary>
/// Rounding policy for monetary values (design.md §4.8): half away from zero,
/// 2 decimals for prices and totals, 4 decimals for costs.
/// </summary>
public static class Money
{
    public const int AmountDecimals = 2;
    public const int CostDecimals = 4;

    public static decimal RoundAmount(decimal value) => Math.Round(value, AmountDecimals, MidpointRounding.AwayFromZero);

    public static decimal RoundCost(decimal value) => Math.Round(value, CostDecimals, MidpointRounding.AwayFromZero);
}
