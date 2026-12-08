namespace MiniSheets.Core.Model;

public enum CurrencyType
{
    EUR,
    USD,
    GBP
}

public static class CurrencyTypeExtensions
{
    private static readonly Dictionary<CurrencyType, string> CurrencyToCode = new()
    {
        [CurrencyType.EUR] = "EUR",
        [CurrencyType.USD] = "USD",
        [CurrencyType.GBP] = "GBP",
    };

    private static readonly Dictionary<CurrencyType, string> CurrencyToSign = new()
    {
        [CurrencyType.EUR] = "€",
        [CurrencyType.USD] = "$",
        [CurrencyType.GBP] = "£",
    };

    private static readonly Dictionary<string, CurrencyType> CodeToCurrency =
        CurrencyToCode.ToDictionary(x => x.Value, x => x.Key);

    private static readonly Dictionary<string, CurrencyType> SignToCurrency =
        CurrencyToSign.ToDictionary(x => x.Value, x => x.Key);

    public static string ToCurrencyCode(this CurrencyType currencyType)
        => CurrencyToCode[currencyType];

    public static string ToCurrencySign(this CurrencyType currencyType)
        => CurrencyToSign[currencyType];

    public static CurrencyType? ToCurrency(this string str)
    {
        try
            { return CodeToCurrency[str]; }
        catch (KeyNotFoundException) {}

        try
            { return SignToCurrency[str]; }
        catch (KeyNotFoundException) {}

        return null;
    }
}
