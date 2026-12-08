namespace MiniSheets.UI;

public class CurrencySelectedEventArgs(string currencyString) : EventArgs
{
    public string CurrencyString { get; } = currencyString;
}
