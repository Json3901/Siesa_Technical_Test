namespace Siesa.Business.Infrastructure.Persistence.Configurations;

/// <summary>Enums are stored as text and closed with a CHECK constraint listing every value (RN-11).</summary>
internal static class EnumCheck
{
    public static string Sql<TEnum>(string column) where TEnum : struct, Enum
        => $"{column} IN ({string.Join(", ", Enum.GetNames<TEnum>().Select(name => $"'{name}'"))})";
}
